using OutilsConsole;

namespace ClientChat
{
    internal class Program
    {
        static async Task Main(string[] args)
        {
            using EcranChat ecran = new EcranChat("ClientChat v2.0");

            string adresse = ecran.LireLigne("Adresse (Entrée = localhost) : ");
            adresse = string.IsNullOrWhiteSpace(adresse) ? "127.0.0.1" : adresse;

            string saisiePort = ecran.LireLigne("Port (Entrée = 5000) : ");
            int port = string.IsNullOrWhiteSpace(saisiePort) ? 5000 : int.TryParse(saisiePort, out int parsedPort) ? parsedPort : 5000;

            ClientChat chat = new();

            chat.MessageRecu += (nom, texte) =>
                ecran.Afficher($"{nom} : {texte}", ConsoleColor.Cyan);

            chat.Arrivee += nom =>
                ecran.Afficher($"{nom} a rejoint la discussion", ConsoleColor.Yellow);

            chat.Depart += nom =>
                ecran.Afficher($"{nom} a quitté la discussion", ConsoleColor.Yellow);

            chat.Deconnexion += raison =>
                ecran.Afficher($"Déconnexion : {raison}", ConsoleColor.Red);

            Reponse accueil = await chat.ConnecterAsync(adresse, port);
            ecran.Afficher(accueil.Texte, ConsoleColor.Yellow);

            string nom = ecran.LireLigne("Entrez votre nom : ");

            try
            {
                await chat.IdentifierAsync(nom);
            }
            catch (ErreurProtocole ex)
            {
                ecran.Afficher(ex.Message, ConsoleColor.Red);
                Pause(ecran);
                return;
            }

            // Changer le sous-titre de l'écran pour afficher le nom et l'adresse du serveur.
            ecran.SousTitre = nom + " @ " + adresse;

            while (true)
            {
                string ligne = ecran.LireLigne();

                // Gère les envois vides 
                if (string.IsNullOrEmpty(ligne))
                    continue;

                if (ligne.StartsWith('/'))
                {
                    string commande = ligne[1..].ToLower();

                    if (commande == "quit")
                    {
                        await chat.QuitterAsync();
                        break;
                    }
                    else
                    {
                        // Gérer les autres commandes
                        Reponse rp = await chat.CommandeAsync(commande);
                        ecran.Afficher(rp.Texte, ConsoleColor.Yellow);
                    }

                    continue;
                }

                ecran.Afficher($"moi : {ligne}", ConsoleColor.DarkGray);
                await chat.EnvoyerMessageAsync(ligne);
            }

            Pause(ecran);
        }

        public static void Pause(EcranChat ecran)
        {
            ecran.Afficher("Appuyez sur une touche pour quitter...");
            ecran.LireLigne();
        }
    }
}
