using System;
using Game.UI.Skins;
using Game.World.Streaming;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.Gameplay
{
    /// <summary>Projected onto the actual yard. Snapshot only after payment, on the same panel as the receipt.</summary>
    sealed class DockTrailView : VisualElement
    {
        static readonly Color Shadow = new Color(.03f, .05f, .08f, .92f);
        static readonly Color Tight = new Color(1f, .74f, .12f);
        static readonly Color PullUp = new Color(.17f, .89f, 1f);
        readonly Camera camera;
        readonly DockTrail trail;
        readonly Vector3 nearest;
        readonly bool marked;
        readonly Label title;
        readonly VisualElement key;
        public readonly Vector3[] Points;
        public bool HasTrail => trail.Length >= .5;

        public DockTrailView(Camera camera, DockTrail trail, DockEnvelope.Footprint dock, WorldStreamer ws, Quaternion yaw)
        {
            this.camera = camera;
            this.trail = trail;
            this.StretchToParentSize();
            style.alignItems = Align.Center;
            style.justifyContent = Justify.FlexEnd;
            style.paddingBottom = 34;
            var skip = Caption("Pomiń · dowolny przycisk");
            skip.style.position = Position.Absolute;
            skip.style.top = skip.style.right = 34;
            Add(skip);
            if (!HasTrail) return;

            // Convert map coordinates before rounding to floats. Include the bay itself in the camera fit.
            Vector3 Local(DockTrail.Point p) => new Vector3((float)(p.X - ws.AnchorX),
                (float)(p.Y - ws.AnchorZ), (float)(p.Z - ws.AnchorY));
            int n = trail.Count;
            Points = new Vector3[2 * n + 4];
            int corrections = 0;
            for (int i = 0; i < n; i++)
            {
                var sample = trail[i];
                Points[i] = Local(sample.Wheels.Left);
                Points[i + n] = Local(sample.Wheels.Right);
                if (sample.Correction) corrections++;
            }
            var centre = new Vector3((float)(dock.X - ws.AnchorX), Points[n - 1].y, (float)(dock.Z - ws.AnchorY));
            for (int i = 0; i < 4; i++)
                Points[2 * n + i] = centre + yaw * new Vector3(
                    (float)dock.Width * (i < 2 ? -.5f : .5f), 0,
                    (float)dock.Length * (i == 0 || i == 3 ? .5f : -.5f));

            title = Caption($"Ślad naczepy · {Math.Round(trail.Length, MidpointRounding.AwayFromZero)} m");
            title.style.position = Position.Absolute;
            title.style.top = title.style.left = 34;
            title.style.unityFontStyleAndWeight = FontStyle.Bold;
            key = new VisualElement();
            key.style.flexDirection = FlexDirection.Row;
            key.style.alignItems = Align.Center;
            key.style.backgroundColor = SkinCatalog.Current.Panel;
            marked = trail.Tightest(dock, out var wheel, out var gap, out bool line);
            if (marked)
            {
                nearest = Local(wheel);
                string edge = line ? "linii" : "przeszkody";
                Legend($"Najbliżej {edge} · {Math.Round(gap * 100)} cm od środka koła", true);
            }
            if (corrections > 0) Legend($"Poprawki · {corrections}", false);
        }

        public void ShowTrail()
        {
            Add(title);
            if (key.childCount > 0) Add(key);
            generateVisualContent += Draw;
            MarkDirtyRepaint();
        }

        static Label Caption(string text)
        {
            var skin = SkinCatalog.Current;
            var label = new Label(text);
            label.style.fontSize = Mathf.Max(24, skin.Data.size);
            label.style.color = skin.Ink;
            label.style.backgroundColor = skin.Panel;
            label.style.paddingTop = label.style.paddingBottom = 12;
            label.style.paddingLeft = label.style.paddingRight = 20;
            return label;
        }

        void Legend(string text, bool diamond)
        {
            var icon = new VisualElement();
            icon.style.width = icon.style.height = 40;
            icon.style.marginLeft = 18;
            icon.generateVisualContent += ctx => Marker(ctx.painter2D, new Vector2(20, 20), diamond);
            key.Add(icon);
            var label = Caption(text);
            label.style.backgroundColor = Color.clear;
            label.style.paddingLeft = 8;
            key.Add(label);
        }

        Vector2 Project(Vector3 point)
        {
            var uv = camera.WorldToViewportPoint(point);
            return new Vector2(uv.x * layout.width, (1 - uv.y) * layout.height);
        }

        void Draw(MeshGenerationContext context)
        {
            if (!camera || layout.width < 1 || layout.height < 1) return;
            var pen = context.painter2D;
            pen.lineJoin = LineJoin.Round;
            pen.lineCap = LineCap.Round;
            int n = trail.Count;
            // Open end faces the yard. A dark stroke keeps both tracks legible on sunlit concrete.
            Stroke(2 * n, 4, Shadow, 7);
            Stroke(2 * n, 4, DockPaint.Good, 4);
            for (int side = 0; side < 2; side++)
            {
                Stroke(side * n, n, Shadow, 8);
                Stroke(side * n, n, Color.white, 4);
            }
            for (int i = 0; i < n; i++)
                if (trail[i].Correction) Marker(pen, Project((Points[i] + Points[i + n]) * .5f), false);
            if (marked) Marker(pen, Project(nearest), true);

            void Stroke(int start, int count, Color color, float width)
            {
                pen.lineWidth = width;
                pen.strokeColor = color;
                pen.BeginPath();
                pen.MoveTo(Project(Points[start]));
                for (int i = 1; i < count; i++) pen.LineTo(Project(Points[start + i]));
                pen.Stroke();
            }
        }

        static void Marker(Painter2D pen, Vector2 p, bool diamond)
        {
            pen.lineWidth = 4;
            pen.strokeColor = Shadow;
            pen.fillColor = diamond ? Tight : PullUp;
            pen.BeginPath();
            if (diamond)
            {
                pen.MoveTo(p + Vector2.up * 16);
                pen.LineTo(p + Vector2.right * 16);
                pen.LineTo(p + Vector2.down * 16);
                pen.LineTo(p + Vector2.left * 16);
                pen.ClosePath();
            }
            else pen.Arc(p, 13, 0f, 360f);
            pen.Fill();
            pen.Stroke();
        }
    }
}
