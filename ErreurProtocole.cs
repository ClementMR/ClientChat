using System;
using System.Collections.Generic;
using System.Text;

namespace ClientChat
{
    internal class ErreurProtocole : Exception
    {
        public Reponse Reponse { get; }

        public ErreurProtocole(Reponse reponse) : base($"Erreur {reponse.Code} : {reponse.Texte}")
        {
            Reponse = reponse;
        }
    }
}
