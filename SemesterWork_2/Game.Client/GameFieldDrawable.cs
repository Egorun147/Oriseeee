using Game.Shared;
using Microsoft.Maui.Graphics;

namespace Game.Client;

public class GameFieldDrawable : IDrawable {
    public List<Player> Players { get; set; } = new List<Player>();
    public List<GamePoint> Points { get; set; } = new List<GamePoint>();
    public int CurrentId { get; set; }
    public int MovingId { get; set; }
    public float MovingPosition { get; set; }
    public float DogPosition { get; set; }
    public int BoatSize { get; set; }
    public int Rage { get; set; }
    public int Speed { get; set; }

    // Центры клеток на картинке 3588 х 960. Индекс в массиве — номер клетки.
    private static readonly PointF[] Cells = {
        new(303, 424), new(439, 379), new(564, 446), new(704, 373),
        new(843, 542), new(989, 367), new(1123, 519), // старт
        new(1274, 435), new(1400, 543), new(1540, 344), new(1699, 450),
        new(1866, 464), new(1983, 308), new(2090, 246), new(2183, 447), new(2312, 513),
        new(2528, 336), new(2705, 478), new(2884, 342), new(3042, 464),
        new(3206, 469) // первая лодка
    };

    private static readonly Color Ink = Color.FromArgb("#1D1421");
    private static readonly Color Gold = Color.FromArgb("#FFDB83");
    private static readonly Color Fire = Color.FromArgb("#FF642E");
    private float scaleX;
    private float scaleY;
    private float radius;

    public void Draw(ICanvas canvas, RectF dirtyRect) {
        if (dirtyRect.Width <= 0 || dirtyRect.Height <= 0) return;

        // Картинку рисует Image под прозрачным GraphicsView. Меняем только слой фишек.
        scaleX = dirtyRect.Width / 3588;
        scaleY = dirtyRect.Height / 960;
        radius = Math.Clamp(Math.Min(62 * scaleX, 49 * scaleY), 7, 18);
        canvas.Font = Microsoft.Maui.Graphics.Font.DefaultBold;

        for (int i = 0; i < 20; i++) {
            PointF center = CellCenter(i);
            float y = center.Y - 2.45f * radius;
            if (i == 2)
                y -= radius;
            float size = Math.Max(10, radius * 1.1f);
            canvas.FillColor = Ink;
            canvas.FillRoundedRectangle(center.X - size * 0.8f, y - size * 0.7f,
                size * 1.6f, size * 1.4f, size * 0.42f);
            DrawText(canvas, i.ToString(), center.X, y, size, Gold);
        }

        DrawDie(canvas);
        DrawBoat(canvas, 3206);
        if (BoatSize == 0) {
            DrawBoat(canvas, 3352);
            DrawBoat(canvas, 3499);
        }

        DrawDog(canvas);
        foreach (Player player in Players) {
            if (!player.Caught)
                DrawPlayer(canvas, player);
        }

        // Координаты метки приходят от сервера в долях ширины и высоты.
        foreach (GamePoint point in Points) {
            float x = point.X * dirtyRect.Width;
            float y = point.Y * dirtyRect.Height;
            canvas.FillColor = Ink;
            canvas.FillCircle(x, y, 5);
            canvas.FillColor = Color.FromArgb(point.Color);
            canvas.FillCircle(x, y, 3.5f);
        }
    }

    private PointF CellCenter(float position) {
        // Например, 5.25 означает четверть пути от клетки 5 к клетке 6.
        int index = (int)position;
        PointF from = Cells[index];
        PointF to = Cells[Math.Min(index + 1, Cells.Length - 1)];
        float part = position - index;
        float x = from.X + (to.X - from.X) * part;
        float y = from.Y + (to.Y - from.Y) * part;
        return new PointF(x * scaleX, y * scaleY);
    }

    private void DrawPlayer(ICanvas canvas, Player player) {
        PointF center = CellCenter(player.Position);
        if (player.Id == MovingId)
            center = CellCenter(MovingPosition);

        // На узкой плитке ставим фишки друг под другом, сохраняя их номера.
        int count = 0;
        int place = 0;
        foreach (Player other in Players) {
            if (!other.Caught && other.Position == player.Position) {
                if (other.Id == player.Id)
                    place = count;
                count++;
            }
        }

        float r = radius;
        if (count > 2)
            r *= 0.78f;
        float x = center.X;
        float y = center.Y + (2 * place - count + 1) * (r + 1);
        if (count > 2)
            y += radius;
        if (player.Id == CurrentId) {
            canvas.FillColor = Colors.White;
            canvas.FillCircle(x, y, r + 3);
        }
        canvas.FillColor = Ink;
        canvas.FillCircle(x, y, r + 1.5f);
        canvas.FillColor = Color.FromArgb(player.Color);
        canvas.FillCircle(x, y, r);
        DrawText(canvas, (player.Seat + 1).ToString(), x, y, Math.Max(10, r * 1.32f), Ink);
    }

    private void DrawDog(ICanvas canvas) {
        PointF center = CellCenter(DogPosition);
        float x = center.X;
        float y = center.Y;
        // Средняя голова выше и крупнее боковых.
        DrawHead(canvas, x - radius, y + radius * 0.55f, radius * 0.72f);
        DrawHead(canvas, x + radius, y + radius * 0.55f, radius * 0.72f);
        DrawHead(canvas, x, y - radius * 0.53f, radius * 0.91f);
    }

    private static void DrawHead(ICanvas canvas, float x, float y, float r) {
        var head = new PathF();
        head.MoveTo(x - r, y - 1.35f * r);
        head.LineTo(x - r * 0.38f, y - r * 0.8f);
        head.LineTo(x + r * 0.38f, y - r * 0.8f);
        head.LineTo(x + r, y - 1.35f * r);
        head.LineTo(x + r * 0.88f, y + r * 0.22f);
        head.LineTo(x, y + r);
        head.LineTo(x - r * 0.88f, y + r * 0.22f);
        head.Close();
        canvas.FillColor = Ink;
        canvas.FillPath(head);
        canvas.StrokeColor = Fire;
        canvas.StrokeSize = Math.Max(1, r * 0.15f);
        canvas.DrawPath(head);
        canvas.StrokeColor = Gold;
        canvas.StrokeSize = Math.Max(1.5f, r * 0.27f);
        canvas.DrawLine(x - r * 0.62f, y - r * 0.27f, x - r * 0.14f, y);
        canvas.DrawLine(x + r * 0.62f, y - r * 0.27f, x + r * 0.14f, y);
    }

    private void DrawBoat(ICanvas canvas, float originalX) {
        float x = originalX * scaleX;
        float y = 469 * scaleY;
        float w = 52 * scaleX;
        float h = 159 * scaleY;
        var hull = new PathF();
        hull.MoveTo(x, y - h);
        hull.LineTo(x + w, y - h * 0.56f);
        hull.LineTo(x + w, y + h * 0.6f);
        hull.LineTo(x, y + h);
        hull.LineTo(x - w, y + h * 0.6f);
        hull.LineTo(x - w, y - h * 0.56f);
        hull.Close();
        canvas.FillColor = Ink;
        canvas.FillPath(hull);
        canvas.StrokeColor = Gold;
        canvas.StrokeSize = 1.5f;
        canvas.DrawPath(hull);
        if (BoatSize == 0)
            DrawText(canvas, "?", x, y, radius * 1.5f, Gold);
        else {
            canvas.FillColor = Gold;
            canvas.FillCircle(x, y - h, radius);
            DrawText(canvas, BoatSize.ToString(), x, y - h, radius * 1.35f, Ink);
        }
    }

    private void DrawDie(ICanvas canvas) {
        // На шкале ярости десять клеток с разными промежутками.
        int[] track = { 85, 169, 255, 339, 428, 533, 619, 704, 789, 876 };
        if (Speed == 0 || Rage < 0 || Rage >= track.Length) return;

        float x = 82 * scaleX;
        float y = track[Rage] * scaleY;
        float r = radius;
        canvas.FillColor = Ink;
        canvas.FillRoundedRectangle(x - r, y - r, 2 * r, 2 * r, 3);
        canvas.StrokeColor = Gold;
        canvas.StrokeSize = 1.5f;
        canvas.DrawRoundedRectangle(x - r, y - r, 2 * r, 2 * r, 3);
        DrawText(canvas, Speed.ToString(), x, y, 1.35f * r, Gold);
    }

    private static void DrawText(ICanvas canvas, string text, float x, float y, float size, Color color) {
        canvas.FontColor = color;
        canvas.FontSize = size;
        canvas.DrawString(text, x - 2 * size, y - size, 4 * size, 2 * size,
            HorizontalAlignment.Center, VerticalAlignment.Center);
    }
}
