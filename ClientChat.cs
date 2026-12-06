using System;
using System.Collections.Generic;
using System.Text;

namespace ClientChat
{
    internal class ClientChat
    {
        public event Action<string, string>? MessageRecu;
        public event Action<string>? Arrivee;
        public event Action<string>? Depart;
        public event Action<string>? Deconnexion;

        public string Nom { get; private set; } = "";
        public bool Connecte => _reseau?.Connecte == true;

        private ClientReseau? _reseau;
        private readonly Queue<TaskCompletionSource<Reponse>> _reponsesEnAttente = new();
        private readonly object _verrouFile = new();
        private readonly SemaphoreSlim _verrouEnvoi = new(1, 1);

        public async Task<Reponse> ConnecterAsync(string adresse, int port)
        {
            _reseau = new ClientReseau(adresse, port);
            await _reseau.ConnecterAsync();

            // La première ligne est le message d'accueil.
            string? ligneAccueil = await _reseau.LireLigneAsync();
            if (ligneAccueil == null)
                throw new IOException("Le serveur a fermé la connexion.");

            // On démarre la lecture continue après le message d'accueil.
            Task reception = Task.Run(BoucleReceptionAsync);

            return Reponse.Analyser(ligneAccueil);
        }

        public async Task<Reponse> CommandeAsync(string commande)
        {
            if (_reseau == null || !Connecte)
                throw new InvalidOperationException("Le client n'est pas connecté.");

            var attente = new TaskCompletionSource<Reponse>(
                TaskCreationOptions.RunContinuationsAsynchronously);

            // Le sémaphore garde le même ordre pour l'envoi et la file.
            await _verrouEnvoi.WaitAsync();
            try
            {
                lock (_verrouFile)
                    _reponsesEnAttente.Enqueue(attente);

                await _reseau.EnvoyerLigneAsync(commande);
            }
            catch (Exception ex)
            {
                TerminerLesAttentes(ex);
                _reseau.Fermer();
                throw;
            }
            finally
            {
                _verrouEnvoi.Release();
            }

            // La boucle de réception complétera cette tâche à l'arrivée de la réponse.
            return await attente.Task;
        }

        public async Task IdentifierAsync(string nom)
        {
            Reponse reponse = await CommandeAsync($"NOM {nom}");

            if (!reponse.EstSucces)
                throw new ErreurProtocole(reponse);

            Nom = nom;
        }

        public async Task<string> EnvoyerMessageAsync(string texte)
        {
            Reponse reponse = await CommandeAsync($"MESSAGE {texte}");

            if (!reponse.EstSucces)
                throw new ErreurProtocole(reponse);

            return reponse.Texte;
        }

        public async Task<string[]> ListerConnectesAsync()
        {
            Reponse reponse = await CommandeAsync("QUI");

            if (!reponse.EstSucces)
                throw new ErreurProtocole(reponse);

            return reponse.Texte.Split(',');
        }

        public async Task QuitterAsync()
        {
            if (!Connecte)
                return;

            try
            {
                Reponse reponse = await CommandeAsync("QUIT");
                if (!reponse.EstSucces)
                    throw new ErreurProtocole(reponse);
            }
            finally
            {
                _reseau?.Fermer();
            }
        }

        private async Task BoucleReceptionAsync()
        {
            try
            {
                string? ligne;

                while (_reseau != null && (ligne = await _reseau.LireLigneAsync()) != null)
                {
                    Reponse reponse = Reponse.Analyser(ligne);

                    // Les codes 6xx sont des notifications spontanées.
                    if (reponse.Code is >= 600 and < 700)
                    {
                        TraiterNotification(reponse);
                        continue;
                    }

                    TaskCompletionSource<Reponse>? attente = null;

                    lock (_verrouFile)
                    {
                        if (_reponsesEnAttente.Count > 0)
                            attente = _reponsesEnAttente.Dequeue();
                    }

                    attente?.TrySetResult(reponse);
                }

                Deconnexion?.Invoke("Le serveur a fermé la connexion.");
            }
            catch (Exception ex)
            {
                TerminerLesAttentes(ex);
                Deconnexion?.Invoke(ex.Message);
            }
        }

        private void TraiterNotification(Reponse reponse)
        {
            switch (reponse.Code)
            {
                case 600:
                    // Format : 600 nom texte du message
                    int espace = reponse.Texte.IndexOf(' ');
                    if (espace >= 0)
                    {
                        string nom = reponse.Texte[..espace];
                        string texte = reponse.Texte[(espace + 1)..];
                        MessageRecu?.Invoke(nom, texte);
                    }
                    break;

                case 610:
                    Arrivee?.Invoke(reponse.Texte);
                    break;

                case 611:
                    Depart?.Invoke(reponse.Texte);
                    break;
            }
        }

        private void TerminerLesAttentes(Exception erreur)
        {
            List<TaskCompletionSource<Reponse>> attentes;

            lock (_verrouFile)
            {
                attentes = _reponsesEnAttente.ToList();
                _reponsesEnAttente.Clear();
            }

            foreach (var attente in attentes)
                attente.TrySetException(erreur);
        }
    }
}
