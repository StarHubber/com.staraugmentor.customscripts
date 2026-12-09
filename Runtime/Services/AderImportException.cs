using System;

namespace AderHighlightingSystem.Services
{
    /// <summary>
    /// Exception für Fehler beim Ader-Daten-Import
    /// </summary>
    public class AderImportException : Exception
    {
        public AderImportException(string message) : base(message)
        {
        }

        public AderImportException(string message, Exception innerException) : base(message, innerException)
        {
        }
    }
}
