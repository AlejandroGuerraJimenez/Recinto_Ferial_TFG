using Fairground.Model;

namespace Fairground.ViewModel
{
    /// <summary>
    /// Short sentence after a finished round or ride. Empty when the notice should stay quiet.
    /// </summary>
    public static class ProgressNoticeText
    {
        public static string From(ProgressNotice notice)
        {
            if (!notice.Announce)
                return "";

            if (notice.MapJustCompleted)
                return "Mapa completo. Puedes seguir jugando.";

            if (notice.UnlockedHard && notice.NewRecord)
                return "¡Nuevo récord! Difícil desbloqueado.";

            if (notice.UnlockedHard)
                return "Difícil desbloqueado.";

            if (notice.NewRecord)
                return "¡Nuevo récord! " + notice.Record;

            if (notice.FirstVisit)
                return "Primera visita guardada.";

            return "";
        }
    }
}
