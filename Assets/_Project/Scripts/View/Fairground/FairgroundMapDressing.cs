using System.Collections.Generic;
using Fairground.Model;
using Fairground.View.Attractions;
using Fairground.View.Attractions.Rendering;
using Fairground.ViewModel;
using TMPro;
using UnityEngine;

namespace Fairground.View
{
    /// <summary>
    /// Graphite board, cyan edge and the two meters. No light per city.
    /// The celebration opens once. Aiming the tab reads the summary again.
    /// </summary>
    public sealed class FairgroundMapDressing
    {
        static readonly Color Graphite = new Color(0.10f, 0.11f, 0.13f, 1f);
        static readonly Color Cyan = new Color(0.20f, 0.86f, 0.95f, 1f);
        static readonly Color Grid = new Color(0.25f, 0.48f, 0.55f, 1f);
        static readonly Color BarTrack = new Color(0.05f, 0.07f, 0.09f, 1f);

        const float BarWidth = 0.22f;

        Transform _root;
        Transform _slab;
        Transform _explorationFill;
        Transform _competitionFill;
        TextMeshPro _exploration;
        TextMeshPro _competition;
        TextMeshPro _summary;
        GameObject _summaryCard;
        Transform _summaryTab;
        ProgressResetControl _reset;
        bool _celebrationLatched;
        bool _celebrationArmed;
        readonly List<Material> _fonts = new List<Material>();
        int _shownExplored = int.MinValue;
        int _shownDestinations = int.MinValue;
        int _shownPoints = int.MinValue;
        int _shownPointsMax = int.MinValue;
        bool _shownSummary;
        bool _shownCelebration;
        bool _hasSummaryText;
        int _summaryExplored = int.MinValue;
        int _summaryDestinations = int.MinValue;
        int _summaryPoints = int.MinValue;
        int _summaryPointsMax = int.MinValue;

        public void Build(Transform parent)
        {
            _root = new GameObject("MapFrame").transform;
            _root.SetParent(parent, false);

            _slab = Cube("Slab", _root, Graphite);
            Edge("EdgeNorth", _root);
            Edge("EdgeSouth", _root);
            Edge("EdgeEast", _root);
            Edge("EdgeWest", _root);
            for (int i = 0; i < 3; i++)
            {
                Cube("GridLon" + i, _root, Grid);
                Cube("GridLat" + i, _root, Grid);
            }

            _exploration = Meter(_root, "Exploracion", out _explorationFill);
            _competition = Meter(_root, "Competicion", out _competitionFill);
            BuildSummary();
            BuildReset();
        }

        public void BindProgress(FairgroundProgress progress)
        {
            if (_reset != null)
                _reset.Bind(progress);
        }

        public void Layout(float eastSpan, float northSpan, bool alongX)
        {
            if (_root == null)
                return;

            float width = alongX ? eastSpan : northSpan;
            float depth = alongX ? northSpan : eastSpan;
            _slab.localScale = new Vector3(width, 0.008f, depth);
            _slab.localPosition = new Vector3(0f, -0.01f, 0f);

            const float lip = 0.012f;
            PlaceEdge("EdgeNorth", new Vector3(0f, 0.01f, depth * 0.5f - lip * 0.5f), new Vector3(width, 0.01f, lip));
            PlaceEdge("EdgeSouth", new Vector3(0f, 0.01f, -depth * 0.5f + lip * 0.5f), new Vector3(width, 0.01f, lip));
            PlaceEdge("EdgeEast", new Vector3(width * 0.5f - lip * 0.5f, 0.01f, 0f), new Vector3(lip, 0.01f, depth));
            PlaceEdge("EdgeWest", new Vector3(-width * 0.5f + lip * 0.5f, 0.01f, 0f), new Vector3(lip, 0.01f, depth));

            for (int i = 0; i < 3; i++)
            {
                float t = (i + 1) / 4f - 0.5f;
                Place(_root, "GridLon" + i, new Vector3(width * t, 0.012f, 0f), new Vector3(0.003f, 0.004f, depth * 0.92f));
                Place(_root, "GridLat" + i, new Vector3(0f, 0.012f, depth * t), new Vector3(width * 0.92f, 0.004f, 0.003f));
            }

            float south = -depth * 0.5f + 0.05f;
            PlaceMeter("Exploracion", -width * 0.22f, south);
            PlaceMeter("Competicion", width * 0.22f, south);
            if (_summaryCard != null)
                _summaryCard.transform.localPosition = new Vector3(0f, 0.08f, south);

            if (_reset != null)
                _reset.Place(new Vector3(width * 0.38f, 0.04f, south));
        }

        /// <summary>True when the celebration flag was just stored and should be saved.</summary>
        public bool Apply(FairgroundProgress progress, bool summaryAimed)
        {
            if (_exploration == null)
                return false;

            bool began = false;
            if (progress != null && progress.TryBeginCelebration())
            {
                _celebrationLatched = true;
                began = true;
            }

            FairgroundMeters meters = FairgroundMeters.From(progress);
            if (_shownExplored != meters.Explored || _shownDestinations != meters.Destinations)
            {
                _exploration.text = "Exploración  " + meters.Explored + "/" + meters.Destinations;
                _shownExplored = meters.Explored;
                _shownDestinations = meters.Destinations;
            }

            if (_shownPoints != meters.Points || _shownPointsMax != meters.PointsMax)
            {
                _competition.text = "Competición  " + meters.Points + "/" + meters.PointsMax;
                _shownPoints = meters.Points;
                _shownPointsMax = meters.PointsMax;
            }

            Fill(_explorationFill, meters.ExplorationFill);
            Fill(_competitionFill, meters.CompetitionFill);

            if (_celebrationLatched && summaryAimed)
                _celebrationArmed = true;
            if (_celebrationArmed && !summaryAimed)
                _celebrationLatched = false;

            HudSignPanel.SetAimed(_summaryTab, summaryAimed);
            bool show = _celebrationLatched || summaryAimed;
            if (_summaryCard != null)
                _summaryCard.SetActive(show);
            if (show && _summary != null)
            {
                if (!_hasSummaryText
                    || _shownSummary != summaryAimed
                    || _shownCelebration != _celebrationLatched
                    || _summaryExplored != meters.Explored
                    || _summaryDestinations != meters.Destinations
                    || _summaryPoints != meters.Points
                    || _summaryPointsMax != meters.PointsMax)
                {
                    string heading = _celebrationLatched ? "Mapa completo" : "Resumen";
                    _summary.text = heading + "\nExploración " + meters.Explored + "/" + meters.Destinations
                        + "\nCompetición " + meters.Points + "/" + meters.PointsMax
                        + "\nPuedes seguir jugando.";
                    _shownSummary = summaryAimed;
                    _shownCelebration = _celebrationLatched;
                    _summaryExplored = meters.Explored;
                    _summaryDestinations = meters.Destinations;
                    _summaryPoints = meters.Points;
                    _summaryPointsMax = meters.PointsMax;
                    _hasSummaryText = true;
                }
            }
            else
            {
                _hasSummaryText = false;
            }

            return began;
        }

        public void ReleaseFonts()
        {
            for (int i = 0; i < _fonts.Count; i++)
            {
                if (_fonts[i] != null)
                    Object.Destroy(_fonts[i]);
            }

            _fonts.Clear();
        }

        void BuildSummary()
        {
            Transform tab = MapButton(_root, "Resumen", new Vector2(0.20f, 0.10f), "Resumen");
            tab.gameObject.AddComponent<SummaryTab>();
            _summaryTab = tab;

            _summaryCard = new GameObject("SummaryCard");
            _summaryCard.transform.SetParent(_root, false);
            Transform summaryBoard = MapPlate(_summaryCard.transform, "Board", new Vector2(0.50f, 0.24f), null, false);
            _summary = HudSignPanel.CaptionOnSign(summaryBoard, "", 0.045f, 0.085f);
            _summary.rectTransform.sizeDelta = new Vector2(0.46f, 0.20f);
            _summary.gameObject.name = "SummaryText";
            _summaryCard.SetActive(false);
        }

        void BuildReset()
        {
            Transform tab = MapButton(_root, "Reiniciar", new Vector2(0.30f, 0.10f), "Borrar progreso");

            var card = new GameObject("ResetCard");
            card.transform.SetParent(_root, false);
            Transform backing = HudSignPanel.Create(card.transform, new Vector2(0.62f, 0.34f), "ResetBacking", false);
            TextMeshPro warning = HudSignPanel.Caption(
                card.transform,
                "Se perderán los récords, los desbloqueos y las visitas.",
                new Vector2(0.56f, 0.12f),
                0.04f,
                0.07f,
                Color.white,
                new Vector3(0f, 0.08f, 0f));
            warning.gameObject.name = "ResetWarning";

            Transform cancel = HudSignPanel.CreateButton(card.transform, new Vector2(0.24f, 0.10f), "Cancelar");
            cancel.localPosition = new Vector3(-0.15f, -0.09f, -0.02f);
            HudSignPanel.CaptionOnSign(cancel, "Cancelar", 0.04f, 0.075f);
            Transform confirm = HudSignPanel.CreateButton(card.transform, new Vector2(0.24f, 0.10f), "Confirmar");
            confirm.localPosition = new Vector3(0.15f, -0.09f, -0.02f);
            HudSignPanel.CaptionOnSign(confirm, "Confirmar", 0.04f, 0.075f);

            card.SetActive(false);
            _reset = tab.gameObject.AddComponent<ProgressResetControl>();
            _reset.Assign(tab, card, cancel, confirm);
        }

        static Transform MapPlate(Transform parent, string name, Vector2 size, string caption, bool clickable)
        {
            Transform plate = HudSignPanel.Create(parent, size, name, clickable);
            plate.localRotation = Quaternion.Euler(90f, 0f, 0f);
            if (!string.IsNullOrEmpty(caption))
                HudSignPanel.CaptionOnSign(plate, caption, 0.04f, 0.075f);
            return plate;
        }

        static Transform MapButton(Transform parent, string name, Vector2 size, string caption)
        {
            Transform plate = HudSignPanel.CreateButton(parent, size, name);
            plate.localRotation = Quaternion.Euler(90f, 0f, 0f);
            HudSignPanel.CaptionOnSign(plate, caption, 0.04f, 0.075f);
            return plate;
        }

        TextMeshPro Meter(Transform parent, string name, out Transform fill)
        {
            var group = new GameObject(name).transform;
            group.SetParent(parent, false);
            Transform track = Cube("Track", group, BarTrack);
            track.localScale = new Vector3(BarWidth, 0.008f, 0.012f);
            track.localPosition = new Vector3(0f, 0.01f, 0f);
            fill = Cube("Fill", group, Cyan);
            fill.localScale = new Vector3(0.004f, 0.01f, 0.01f);
            return Text(group, "Label", new Vector3(0f, 0.035f, 0f), 1.1f);
        }

        void PlaceMeter(string name, float x, float z)
        {
            Transform group = _root.Find(name);
            if (group == null)
                return;

            group.localPosition = new Vector3(x, 0.02f, z);
        }

        static void Fill(Transform fill, float amount)
        {
            if (fill == null)
                return;

            float width = Mathf.Max(0.004f, BarWidth * Mathf.Clamp01(amount));
            fill.localScale = new Vector3(width, 0.01f, 0.01f);
            fill.localPosition = new Vector3(-BarWidth * 0.5f + width * 0.5f, 0.012f, 0f);
        }

        static Transform Edge(string name, Transform parent)
        {
            return Cube(name, parent, Cyan);
        }

        void PlaceEdge(string name, Vector3 position, Vector3 scale)
        {
            Place(_root, name, position, scale);
        }

        static void Place(Transform root, string name, Vector3 position, Vector3 scale)
        {
            Transform piece = root.Find(name);
            if (piece == null)
                return;

            piece.localPosition = position;
            piece.localScale = scale;
        }

        TextMeshPro Text(Transform parent, string name, Vector3 localPosition, float font)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Vector3 parentScale = parent.localScale;
            // Cube buttons are thin slabs. A label parented to them inherits that squash
            // and disappears, so the caption keeps a world size and sits just above the face.
            float sx = Mathf.Max(0.0001f, Mathf.Abs(parentScale.x));
            float sy = Mathf.Max(0.0001f, Mathf.Abs(parentScale.y));
            float sz = Mathf.Max(0.0001f, Mathf.Abs(parentScale.z));
            bool slab = sy < 0.05f && (sx > sy * 2f || sz > sy * 2f);
            if (slab)
            {
                go.transform.localPosition = new Vector3(0f, 0.5f + 0.002f / sy, 0f);
                // The 90 degree pitch maps the text's vertical axis to the slab's Z axis.
                go.transform.localScale = new Vector3(0.12f / sx, 0.12f / sz, 0.12f / sy);
            }
            else
            {
                go.transform.localPosition = localPosition;
                go.transform.localScale = Vector3.one * 0.12f;
            }

            go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var text = go.AddComponent<TextMeshPro>();
            text.font = TmpFontResolver.Font();
            text.text = name;
            text.alignment = TextAlignmentOptions.Center;
            text.color = Color.white;
            text.fontSize = font;
            text.rectTransform.sizeDelta = slab ? new Vector2(sx, sz) * 7.6f : new Vector2(0.34f, 0.06f);
            text.enableAutoSizing = slab;
            if (slab)
            {
                text.fontSizeMin = 0.35f;
                text.fontSizeMax = font;
            }

            _fonts.Add(text.fontMaterial);
            return text;
        }

        static Transform Cube(string name, Transform parent, Color color)
        {
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = name;
            cube.transform.SetParent(parent, false);
            PrimitiveMaterialApplier.Apply(cube, color);
            Collider collider = cube.GetComponent<Collider>();
            if (collider != null && name != "Resumen" && name != "Reiniciar" && name != "Cancelar" && name != "Confirmar")
                Object.Destroy(collider);
            return cube.transform;
        }
    }

    /// <summary>Hit target for the map summary. Aiming it opens the card.</summary>
    public sealed class SummaryTab : MonoBehaviour
    {
    }
}
