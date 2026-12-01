using UnityEngine;

namespace Capers.Core
{
    public static class SessionProgress
    {
        private const string Prefix = "Capers.Journey.v03.";
        public static int Chapter => PlayerPrefs.GetInt(Prefix + "chapter");
        public static int Completed => PlayerPrefs.GetInt(Prefix + "education");
        public static string FinalResult
        {
            get
            {
                string result = PlayerPrefs.GetString(Prefix + "final", "");
                if (result.StartsWith("Captured.", System.StringComparison.Ordinal))
                    return "Captura. El rayo cruzó el horizonte y no pudo regresar.";
                if (result.StartsWith("Close pass achieved.", System.StringComparison.Ordinal))
                    return "Paso cercano logrado. El rayo se desvió y escapó.";
                if (result.StartsWith("Escaped.", System.StringComparison.Ordinal))
                    return "Escape. El rayo se desvió más lejos del agujero negro.";
                if (result.StartsWith("Unresolved ", System.StringComparison.Ordinal))
                    return "Resultado sin resolver dentro del límite numérico.";
                return result;
            }
        }

        public static void Enter(int chapter)
        {
            PlayerPrefs.SetInt(Prefix + "chapter", chapter);
            PlayerPrefs.Save();
        }

        public static void RecordExperiment(int index)
        {
            PlayerPrefs.SetInt(Prefix + "education", Completed | (1 << index));
            PlayerPrefs.Save();
        }

        public static void RecordFinal(string result)
        {
            PlayerPrefs.SetString(Prefix + "final", result);
            PlayerPrefs.Save();
        }

        public static void Reset()
        {
            PlayerPrefs.DeleteKey(Prefix + "chapter");
            PlayerPrefs.DeleteKey(Prefix + "education");
            PlayerPrefs.DeleteKey(Prefix + "final");
            PlayerPrefs.Save();
        }
    }
}
