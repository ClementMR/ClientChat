using System;
using System.Collections.Generic;
using System.Net.Sockets;
using System.Text;

namespace ClientChat
{
    internal class ClientReseau(string adresse, int port)
    {
        public string adresse = adresse;
        public int port = port;

        private readonly TcpClient _client = new(AddressFamily.InterNetwork);
        private NetworkStream? _flux;
        private StreamReader? _lecteur;
        private StreamWriter? _ecrivain;

        public bool Connecte { get; private set; }

        public async Task ConnecterAsync()
        {
            try
            {
                await _client.ConnectAsync(adresse, port);

                _flux = _client.GetStream();
                _lecteur = new StreamReader(_flux, new UTF8Encoding(false));
                _ecrivain = new StreamWriter(_flux, new UTF8Encoding(false)) { NewLine = "\n", AutoFlush = true };
            }
            catch (SocketException ex)
            {
                Console.WriteLine("Connexion impossible : " + ex.Message);
                Connecte = false;
                return;
            }

            Console.WriteLine("Connecté à " + _client.Client.RemoteEndPoint + " depuis " + _client.Client.LocalEndPoint);

            Connecte = true;
        }

        public async Task EnvoyerLigneAsync(string ligne)
        {
            if (!Connecte)
            {
                throw new InvalidOperationException("Le client n'est pas connecté.");
            }

            await _ecrivain.WriteLineAsync(ligne);
        }

        // null si le serveur a fermé
        public async Task<string?> LireLigneAsync()
        {
            if (!Connecte)
            {
                throw new InvalidOperationException("Le client n'est pas connecté.");
            }

            return await _lecteur.ReadLineAsync();
        }

        public void Fermer()
        {
            Connecte = false;
            _lecteur?.Close();
            _ecrivain?.Close();
            _client.Close();
        }
    }
}
