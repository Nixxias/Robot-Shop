using System.Text;
using TMPro;
using UnityEngine;
using Warsztat.Machine;
using Warsztat.Robot;

namespace Warsztat.Game
{
    /// <summary>
    /// Warstwa widoku gry: tablica zadań na ścianie – bieżący cel, postęp zlecenia, czas,
    /// pomyłki, rekord, stan robota i maszyny oraz to, co gracz trzyma w ręce.
    /// </summary>
    public class GameBoard : MonoBehaviour
    {
        public GameManager game;
        public RobotController robot;
        public MachineController machine;
        public TMP_Text text;
        public float refreshInterval = 0.2f;

        static readonly string Green = GameColor.Green.ToRichTextHex();
        static readonly string Amber = GameColor.Amber.ToRichTextHex();
        static readonly string Red = GameColor.Red.ToRichTextHex();

        readonly StringBuilder _sb = new StringBuilder();
        float _nextRefresh;

        void Update()
        {
            if (Time.time < _nextRefresh || text == null || game == null) return;
            _nextRefresh = Time.time + refreshInterval;
            text.text = Build();
        }

        string Build()
        {
            _sb.Clear();
            _sb.Append("<size=125%><b>ZLECENIE: ").Append(game.targetMechanisms).Append(" MECHANIZMÓW</b></size>\n");

            if (game.Stage == GameStage.Finished)
            {
                _sb.Append("<color=").Append(Green).Append("><b>ZLECENIE WYKONANE!</b></color>\n");
                _sb.Append("Czas: <b>").Append(GameManager.FormatTime(game.ElapsedTime)).Append("</b>");
                if (game.NewRecord) _sb.Append("  <color=").Append(Amber).Append(">NOWY REKORD!</color>");
                _sb.Append("\nOcena: <b>").Append(game.Stars).Append("/3</b>   Pomyłki: ").Append(game.Mistakes);
                _sb.Append("\nRekord: ").Append(GameManager.FormatTime(game.BestTime));
                _sb.Append("\n\n<color=").Append(Amber).Append(">Naciśnij START na maszynie, aby zagrać ponownie.</color>");
                return _sb.ToString();
            }

            string color = game.Stage == GameStage.Blackout ? Red : Amber;
            _sb.Append("<color=").Append(color).Append("><b>CEL:</b> ").Append(game.Objective).Append("</color>\n\n");

            // pasek postępu
            _sb.Append("Postęp: <b>[");
            for (int i = 0; i < game.targetMechanisms; i++) _sb.Append(i < game.Produced ? "#" : "-");
            _sb.Append("] ").Append(game.Produced).Append("/").Append(game.targetMechanisms).Append("</b>");
            _sb.Append("    Czas: <b>").Append(GameManager.FormatTime(game.ElapsedTime)).Append("</b>");
            _sb.Append("    Pomyłki: ").Append(game.Mistakes).Append("\n");
            if (game.BestTime > 0f) _sb.Append("Rekord: ").Append(GameManager.FormatTime(game.BestTime)).Append("\n");

            _sb.Append("\nRobot: ").Append(robot != null ? robot.Activity : "—").Append("\n");
            if (machine != null)
            {
                _sb.Append("Maszyna: ");
                if (!machine.IsPowered) _sb.Append("<color=").Append(Red).Append(">BRAK PRĄDU</color>");
                else if (machine.IsRunning) _sb.Append("<color=").Append(Green).Append(">włączona</color>");
                else _sb.Append("wyłączona");
                _sb.Append("   moc ").Append(Mathf.RoundToInt(machine.Power * 100f)).Append("%");
                _sb.Append(" (produkcja ").Append(machine.CurrentProduceTime.ToString("0.0")).Append(" s)\n");
            }
            _sb.Append("W ręce: ").Append(game.HeldItem);
            return _sb.ToString();
        }
    }
}
