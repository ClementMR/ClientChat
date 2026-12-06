using System;
using System.Collections.Generic;
using System.Text;

namespace ClientChat
{
    internal class Reponse(int code, string texte)
    {
        public int Code { get; } = code;
        public string Texte { get; } = texte;

        public bool EstSucces => Code >= 200 && Code < 300;

        public static Reponse Analyser(string ligne)
        {
            if (string.IsNullOrWhiteSpace(ligne))
                throw new FormatException("La réponse est vide.");

            string[] separator = ligne.Split(" ");
            string texte = ligne.Substring(separator[0].Length + 1, ligne.Length - separator[0].Length - 1);

            if (!int.TryParse(separator[0], out int code))
                throw new FormatException($"Code de réponse invalide : {separator[0]}");

            return new Reponse(code, texte);
        }
    }
}
