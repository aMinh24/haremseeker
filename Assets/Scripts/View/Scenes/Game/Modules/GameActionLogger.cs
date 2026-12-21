using System.IO;
using UnityEngine;

namespace Game
{
    public class GameActionLogger
    {
        private const string FILE_NAME = "GameAction";
        private StreamWriter _writer;
        static string _filepath => Application.persistentDataPath + "/" + FILE_NAME;
        private string _variantId;
        public string LogText { get; private set; }

        public GameActionLogger(string variantId = null)
        {
            _variantId = variantId;
            LogText = "";
            Debug.Log("Logger initialized");
            Debug.Log($"Log file located in {_filepath}");
        }

        private void Log(string message = "")
        {
            LogText += message + "\n";
;            // var writer = new StreamWriter(_filepath + $"_{(_variantId ?? "default")}.log", true);
            // writer.WriteLine(message);
            // writer.Close();
        }
        
        public void Info(string message = "'///^///'")
        {
            Log($"[INFO] {message}");
        }

        public void ConditionalInfo(string message = "", bool isTrue = false, string note = null, bool shouldShowFalsy = false)
        {
            if (!isTrue && !shouldShowFalsy) return;
            Log($"[{isTrue}] {message} {(!string.IsNullOrEmpty(note) ? $"({note})" : "")}");
        }
    }
}