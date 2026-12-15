using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Campaign.UI
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class CampaignStrategyLineChart : MaskableGraphic
    {
        [SerializeField] private float _lineThickness = 2.4f;
        [SerializeField] private float _targetThickness = 2.0f;
        [SerializeField] private Color _lineColor = new Color(0.18f, 0.42f, 0.78f, 1f);
        [SerializeField] private Color _targetColor = new Color(0.86f, 0.68f, 0.12f, 1f);
        [SerializeField] private Color _fillColor = new Color(0.25f, 0.45f, 0.75f, 0.10f);
        [SerializeField] private Color _axisColor = new Color(0.25f, 0.18f, 0.10f, 0.28f);
        [SerializeField] private bool _drawFill = true;
        [SerializeField] private float _dashLength = 7f;
        [SerializeField] private float _gapLength = 4.5f;

        public const float PlotVerticalPad = 3f;

        private readonly List<float> _progressionNorm = new List<float>();
        private float _targetEndNorm = 1f;
        private int _sharedMaxY = 1;

        public int SharedMaxY => Mathf.Max(1, _sharedMaxY);

        public void SetValues(
            IReadOnlyList<int> progression,
            int sharedMaxY = 0,
            int targetEndSilver = 0)
        {
            _progressionNorm.Clear();

            int seriesMax = 1;
            if (progression != null)
            {
                for (int i = 0; i < progression.Count; i++)
                    seriesMax = Mathf.Max(seriesMax, progression[i]);
            }

            seriesMax = Mathf.Max(seriesMax, Mathf.Max(0, targetEndSilver));
            _sharedMaxY = sharedMaxY > 0 ? Mathf.Max(1, sharedMaxY) : seriesMax;
            _targetEndNorm = Mathf.Clamp01(Mathf.Max(0, targetEndSilver) / (float)_sharedMaxY);

            if (progression != null)
            {
                for (int i = 0; i < progression.Count; i++)
                    _progressionNorm.Add(Mathf.Clamp01(progression[i] / (float)_sharedMaxY));
            }

            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect rect = GetPixelAdjustedRect();
            if (rect.width < 2f || rect.height < 2f)
                return;

            float padB = PlotVerticalPad;
            float padT = PlotVerticalPad;
            float left = rect.xMin;
            float right = rect.xMax;
            float bottom = rect.yMin + padB;
            float top = rect.yMax - padT;
            float w = Mathf.Max(1f, right - left);
            float h = Mathf.Max(1f, top - bottom);

            AddLine(vh, new Vector2(left, bottom), new Vector2(right, bottom), 1f, _axisColor);
            AddLine(vh, new Vector2(left, bottom + h * 0.5f), new Vector2(right, bottom + h * 0.5f), 1f, _axisColor);

            Vector2 targetStart = new Vector2(left, bottom);
            Vector2 targetEnd = new Vector2(right, bottom + _targetEndNorm * h);
            AddDashedLine(vh, targetStart, targetEnd, _targetThickness, _targetColor, _dashLength, _gapLength);

            if (_progressionNorm.Count == 0)
                return;

            var points = new List<Vector2>(_progressionNorm.Count);
            for (int i = 0; i < _progressionNorm.Count; i++)
            {
                float t = _progressionNorm.Count == 1 ? 0f : i / (float)(_progressionNorm.Count - 1);
                float x = left + t * w;
                float y = bottom + _progressionNorm[i] * h;
                points.Add(new Vector2(x, y));
            }

            if (_drawFill && points.Count >= 2)
            {
                for (int i = 0; i < points.Count - 1; i++)
                {
                    Vector2 a = points[i];
                    Vector2 b = points[i + 1];
                    AddQuad(vh, new Vector2(a.x, bottom), a, b, new Vector2(b.x, bottom), _fillColor);
                }
            }

            for (int i = 0; i < points.Count - 1; i++)
                AddLine(vh, points[i], points[i + 1], _lineThickness, _lineColor);

            for (int i = 0; i < points.Count; i++)
                AddPoint(vh, points[i], 2.0f, _lineColor);
        }

        private static void AddDashedLine(
            VertexHelper vh,
            Vector2 a,
            Vector2 b,
            float thickness,
            Color color,
            float dashLength,
            float gapLength)
        {
            float dist = Vector2.Distance(a, b);
            if (dist < 0.01f)
                return;

            Vector2 dir = (b - a) / dist;
            float dash = Mathf.Max(1f, dashLength);
            float gap = Mathf.Max(0.5f, gapLength);
            float t = 0f;
            bool draw = true;
            while (t < dist - 0.01f)
            {
                float span = draw ? dash : gap;
                float t1 = Mathf.Min(dist, t + span);
                if (draw)
                    AddLine(vh, a + dir * t, a + dir * t1, thickness, color);
                t = t1;
                draw = !draw;
            }
        }

        private static void AddLine(VertexHelper vh, Vector2 a, Vector2 b, float thickness, Color color)
        {
            Vector2 dir = (b - a).normalized;
            if (dir.sqrMagnitude < 0.0001f)
                return;
            Vector2 n = new Vector2(-dir.y, dir.x) * (thickness * 0.5f);
            AddQuad(vh, a - n, a + n, b + n, b - n, color);
        }

        private static void AddPoint(VertexHelper vh, Vector2 p, float radius, Color color)
        {
            AddQuad(
                vh,
                p + new Vector2(-radius, -radius),
                p + new Vector2(-radius, radius),
                p + new Vector2(radius, radius),
                p + new Vector2(radius, -radius),
                color);
        }

        private static void AddQuad(
            VertexHelper vh,
            Vector2 bl,
            Vector2 tl,
            Vector2 tr,
            Vector2 br,
            Color color)
        {
            int start = vh.currentVertCount;
            vh.AddVert(bl, color, Vector2.zero);
            vh.AddVert(tl, color, Vector2.zero);
            vh.AddVert(tr, color, Vector2.zero);
            vh.AddVert(br, color, Vector2.zero);
            vh.AddTriangle(start, start + 1, start + 2);
            vh.AddTriangle(start + 2, start + 3, start);
        }
    }
}
