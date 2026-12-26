using UnityEngine;
using UnityEngine.UIElements;

namespace Game.UI.Skins
{
    /// <summary>The whole route of a course from A to B over the main roads, north up. Drawn once, no texture.</summary>
    public sealed class RouteMap : VisualElement
    {
        const float Margin = 44f, Marker = 17f;
        readonly CoursePreview preview;
        readonly Skin skin;
        readonly Label start, goal;

        public RouteMap(CoursePreview data, Skin look)
        {
            preview = data;
            skin = look;
            AddToClassList("route-map");
            pickingMode = PickingMode.Ignore;
            style.flexGrow = 1;
            style.minHeight = 260;
            style.overflow = Overflow.Hidden;
            style.backgroundColor = skin.Row;
            // The clipping of this element applies to its children, so the lines are drawn in one.
            var lines = new VisualElement { pickingMode = PickingMode.Ignore };
            lines.StretchToParentSize();
            lines.generateVisualContent += Draw;
            Add(lines);
            start = Letter("A");
            goal = Letter("B");
            var credit = new Label("© OpenStreetMap contributors") { pickingMode = PickingMode.Ignore };
            credit.style.position = Position.Absolute;
            credit.style.left = 8;
            credit.style.bottom = 4;
            credit.style.fontSize = 14;
            credit.style.color = skin.Muted;
            Add(credit);
            RegisterCallback<GeometryChangedEvent>(_ => PlaceLetters());
        }

        Label Letter(string text)
        {
            var label = new Label(text) { pickingMode = PickingMode.Ignore };
            label.style.position = Position.Absolute;
            label.style.width = label.style.height = Marker * 2;
            label.style.paddingLeft = label.style.paddingRight = label.style.paddingTop = label.style.paddingBottom = 0;
            label.style.marginLeft = label.style.marginRight = label.style.marginTop = label.style.marginBottom = 0;
            label.style.unityTextAlign = TextAnchor.MiddleCenter;
            label.style.unityFontStyleAndWeight = FontStyle.Bold;
            label.style.fontSize = 20;
            label.style.color = skin.OnAccent;
            Add(label);
            return label;
        }

        Vector2 Point(int[] xy, int i, (float scale, float dx, float dy) fit) =>
            // Subtract in double: EPSG metres times the scale lose pixels in float.
            new Vector2((float)(xy[i] * (double)fit.scale + fit.dx), (float)(fit.dy - xy[i + 1] * (double)fit.scale));

        void PlaceLetters()
        {
            if (preview.route.Length < 4) return;
            var fit = preview.Fit(contentRect.width, contentRect.height, Margin);
            Put(start, Point(preview.route, 0, fit));
            Put(goal, Point(preview.route, preview.route.Length - 2, fit));
        }

        static void Put(VisualElement label, Vector2 at)
        {
            label.style.left = at.x - Marker;
            label.style.top = at.y - Marker;
        }

        void Draw(MeshGenerationContext context)
        {
            var fit = preview.Fit(contentRect.width, contentRect.height, Margin);
            if (fit.scale <= 0f || preview.route.Length < 4) return;
            var painter = context.painter2D;
            painter.lineJoin = LineJoin.Round;
            painter.lineCap = LineCap.Round;
            painter.strokeColor = new Color(skin.Muted.r, skin.Muted.g, skin.Muted.b, 0.45f);
            painter.lineWidth = 2f;
            foreach (var road in preview.roads) Stroke(painter, road.xy, fit);
            painter.strokeColor = skin.Accent;
            painter.lineWidth = 6f;
            Stroke(painter, preview.route, fit);
            painter.fillColor = skin.Accent;
            foreach (int i in new[] { 0, preview.route.Length - 2 })
            {
                painter.BeginPath();
                painter.Arc(Point(preview.route, i, fit), Marker, 0f, 360f);
                painter.Fill();
            }
        }

        void Stroke(Painter2D painter, int[] xy, (float, float, float) fit)
        {
            if (xy.Length < 4) return;
            painter.BeginPath();
            painter.MoveTo(Point(xy, 0, fit));
            for (int i = 2; i + 1 < xy.Length; i += 2) painter.LineTo(Point(xy, i, fit));
            painter.Stroke();
        }
    }
}
