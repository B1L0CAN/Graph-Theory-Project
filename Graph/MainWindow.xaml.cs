using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Controls;

namespace Graph
{
    public partial class MainWindow : Window
    {
        private readonly Dictionary<string, Point> _pos = new();
        private readonly Dictionary<string, List<(string v, double w)>> _adj = new();
        private readonly Dictionary<(string u, string v), double> _edgeWeight = new();
        private readonly Dictionary<string, string> _productNode = new();
        private readonly List<Shape> _routeShapes = new();

        private const string START = "Giriş";
        private const string FINISH = "Çıkış";

        public MainWindow()
        {
            InitializeComponent();
            BuildGraph();
            DrawBaseGraph();
            MapProducts();
            UpdateProductCheckboxTexts();   // -> “Süt (A1)” biçiminde yaz
        }

        // -------------------- GRAF --------------------
        private void BuildGraph()
        {
            // (aynı topoloji; gerekirse değiştirebilirsin)
            AddNode(START, 80, 620);
            AddNode(FINISH, 220, 640);

            AddNode("A1", 160, 520);
            AddNode("A2", 320, 520);
            AddNode("A3", 480, 520);
            AddNode("A4", 640, 520);
            AddNode("A5", 800, 520);
            AddNode("A6", 960, 520);
            AddNode("A7", 1120, 520);

            AddNode("B1", 200, 380);
            AddNode("B2", 360, 380);
            AddNode("B3", 520, 380);
            AddNode("B4", 680, 380);
            AddNode("B5", 840, 380);
            AddNode("B6", 1000, 380);

            AddNode("C1", 240, 240);
            AddNode("C2", 480, 240);
            AddNode("C3", 720, 240);
            AddNode("C4", 960, 240);

            AddNode("D1", 320, 100);
            AddNode("D2", 600, 100);
            AddNode("D3", 880, 100);

            void E(string u, string v) => AddUndirected(u, v);

            E(START, "A1"); E("A1", "A2"); E("A2", "A3"); E("A3", "A4");
            E("A4", "A5"); E("A5", "A6"); E("A6", "A7"); E("A1", FINISH);

            E("A1", "B1"); E("A2", "B2"); E("A3", "B3"); E("A4", "B4"); E("A5", "B5"); E("A6", "B6");
            E("A2", "B1"); E("A3", "B2"); E("A4", "B3"); E("A5", "B4"); E("A6", "B5");

            E("B1", "B2"); E("B2", "B3"); E("B3", "B4"); E("B4", "B5"); E("B5", "B6");

            E("B1", "C1"); E("B2", "C2"); E("B3", "C2"); E("B4", "C3"); E("B5", "C3"); E("B6", "C4");

            E("C1", "C2"); E("C2", "C3"); E("C3", "C4");

            E("C1", "D1"); E("C2", "D2"); E("C3", "D2"); E("C4", "D3");

            E("D1", "D2"); E("D2", "D3");
        }

        private void AddNode(string name, double x, double y)
        {
            _pos[name] = new Point(x, y);
            if (!_adj.ContainsKey(name)) _adj[name] = new List<(string v, double w)>();
        }

        // ölçekli mesafe (küçük sayılar) + 10'a yuvarlama
        private double ScaledDistance(string a, string b)
        {
            var p = _pos[a]; var q = _pos[b];
            double d = Math.Sqrt((p.X - q.X) * (p.X - q.X) + (p.Y - q.Y) * (p.Y - q.Y));
            double scaled = d / 5.0;
            return Math.Round(scaled / 10.0) * 10.0;
        }

        private void AddUndirected(string u, string v)
        {
            double w = ScaledDistance(u, v);
            _adj[u].Add((v, w));
            _adj[v].Add((u, w));
            var key = u.CompareTo(v) < 0 ? (u, v) : (v, u);
            _edgeWeight[key] = w;
        }

        // -------------------- ÇİZİM --------------------
        private void DrawBaseGraph()
        {
            GraphCanvas.Children.Clear();

            // Kenarlar + etiketler
            var drawn = new HashSet<(string, string)>();
            foreach (var u in _adj.Keys)
            {
                foreach (var (v, _) in _adj[u])
                {
                    var key = u.CompareTo(v) < 0 ? (u, v) : (v, u);
                    if (drawn.Contains(key)) continue;
                    drawn.Add(key);

                    var a = _pos[u]; var b = _pos[v];
                    DrawEdge(a, b, Brushes.Black, 2, "base");
                    DrawEdgeLabel(a, b, _edgeWeight[key]);   // kalın kırmızı
                }
            }

            // Düğümler + mavi-label
            foreach (var (name, p) in _pos)
            {
                DrawNode(p, name);
            }
        }

        private Ellipse DrawNode(Point p, string label, double r = 10)
        {
            var el = new Ellipse
            {
                Width = r * 2,
                Height = r * 2,
                Fill = (label == START || label == FINISH) ? Brushes.LightGreen : Brushes.White,
                Stroke = Brushes.Black,
                StrokeThickness = 2
            };
            Canvas.SetLeft(el, p.X - r);
            Canvas.SetTop(el, p.Y - r);
            GraphCanvas.Children.Add(el);

            // Label'ı biraz yukarı-sağa kaydır ki çizgiyle çakışmasın
            var tb = new TextBlock
            {
                Text = label
            };
            tb.Style = (Style)FindResource("NodeLabel");
            Canvas.SetLeft(tb, p.X + r + 6);
            Canvas.SetTop(tb, p.Y - (r + 14));
            GraphCanvas.Children.Add(tb);
            return el;
        }

        private Line DrawEdge(Point a, Point b, Brush color, double th, string tag)
        {
            var line = new Line
            {
                X1 = a.X,
                Y1 = a.Y,
                X2 = b.X,
                Y2 = b.Y,
                Stroke = color,
                StrokeThickness = th,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                Tag = tag
            };
            GraphCanvas.Children.Add(line);
            return line;
        }

        private void DrawEdgeLabel(Point a, Point b, double w)
        {
            var mid = new Point((a.X + b.X) / 2.0, (a.Y + b.Y) / 2.0);
            var tb = new TextBlock { Text = $"{w:0}" };
            tb.Style = (Style)FindResource("EdgeLabel");
            // Etiketi çizgiden hafif yukarı koy
            Canvas.SetLeft(tb, mid.X - 10);
            Canvas.SetTop(tb, mid.Y - 18);
            GraphCanvas.Children.Add(tb);
        }

        private void ClearRoute()
        {
            foreach (var s in _routeShapes) GraphCanvas.Children.Remove(s);
            _routeShapes.Clear();
        }

        private void DrawRoutePath(IList<string> path)
        {
            for (int i = 0; i < path.Count - 1; i++)
            {
                var a = _pos[path[i]];
                var b = _pos[path[i + 1]];

                // Kırmızı segment
                var line = DrawEdge(a, b, Brushes.Red, 4, "route");
                _routeShapes.Add(line);

                // Segment ortasına yön oku
                DrawArrowMarker(a, b);
            }
        }


        // -------------------- ÜRÜN EŞLEME --------------------
        private void MapProducts()
        {
            _productNode["Süt"] = "A1";
            _productNode["Ekmek"] = "B2";
            _productNode["Yumurta"] = "A3";
            _productNode["Peynir"] = "A5";
            _productNode["Yoğurt"] = "A6";
            _productNode["Domates"] = "C1";
            _productNode["Salatalık"] = "C2";
            _productNode["Makarna"] = "B3";
            _productNode["Pirinç"] = "B4";
            _productNode["Şeker"] = "D1";
            _productNode["Tuz"] = "D2";
            _productNode["Çay"] = "C4";
            _productNode["Kahve"] = "B6";
            _productNode["Ayçiçek Yağı"] = "A7";
            _productNode["Un"] = "A4";
            _productNode["Meyve"] = "D3";
            _productNode["Sebze"] = "C1";
            _productNode["Atıştırmalık"] = "B1";
            _productNode["Temizlik Ürünleri"] = "C2";
            _productNode["Kağıt Ürünleri"] = "C3";
        }

        private void UpdateProductCheckboxTexts()
        {
            var pairs = new List<(CheckBox cb, string product)>
            {
                (CbSut,"Süt"), (CbEkmek,"Ekmek"), (CbYumurta,"Yumurta"),
                (CbPeynir,"Peynir"), (CbYogurt,"Yoğurt"), (CbDomates,"Domates"),
                (CbSalatalik,"Salatalık"), (CbMakarna,"Makarna"), (CbPirinç,"Pirinç"),
                (CbSeker,"Şeker"), (CbTuz,"Tuz"), (CbCay,"Çay"),
                (CbKahve,"Kahve"), (CbYag,"Ayçiçek Yağı"), (CbUn,"Un"),
                (CbMeyve,"Meyve"), (CbSebze,"Sebze"), (CbAtistirmalik,"Atıştırmalık"),
                (CbTemizlik,"Temizlik Ürünleri"), (CbKagit,"Kağıt Ürünleri")
            };

            foreach (var (cb, product) in pairs)
            {
                if (_productNode.TryGetValue(product, out var node))
                    cb.Content = $"{product} ({node})";
            }
        }

        private IEnumerable<string> SelectedProductNodes()
        {
            var list = new List<(CheckBox cb, string product)>
            {
                (CbSut,"Süt"), (CbEkmek,"Ekmek"), (CbYumurta,"Yumurta"),
                (CbPeynir,"Peynir"), (CbYogurt,"Yoğurt"), (CbDomates,"Domates"),
                (CbSalatalik,"Salatalık"), (CbMakarna,"Makarna"), (CbPirinç,"Pirinç"),
                (CbSeker,"Şeker"), (CbTuz,"Tuz"), (CbCay,"Çay"),
                (CbKahve,"Kahve"), (CbYag,"Ayçiçek Yağı"), (CbUn,"Un"),
                (CbMeyve,"Meyve"), (CbSebze,"Sebze"), (CbAtistirmalik,"Atıştırmalık"),
                (CbTemizlik,"Temizlik Ürünleri"), (CbKagit,"Kağıt Ürünleri")
            };

            foreach (var (cb, product) in list)
                if (cb.IsChecked == true && _productNode.TryGetValue(product, out var node))
                    yield return node;
        }

        // -------------------- ALGORİTMALAR --------------------
        private (Dictionary<string, double> dist, Dictionary<string, string?> prev) Dijkstra(string src)
        {
            var dist = _pos.Keys.ToDictionary(k => k, _ => double.PositiveInfinity);
            var prev = _pos.Keys.ToDictionary(k => k, _ => (string?)null);
            var visited = new HashSet<string>();
            dist[src] = 0;

            while (visited.Count < _pos.Count)
            {
                string? u = null; double best = double.PositiveInfinity;
                foreach (var kv in dist)
                    if (!visited.Contains(kv.Key) && kv.Value < best) { best = kv.Value; u = kv.Key; }
                if (u == null) break;
                visited.Add(u);

                foreach (var (v, w) in _adj[u])
                {
                    if (visited.Contains(v)) continue;
                    double nd = dist[u] + w;
                    if (nd < dist[v]) { dist[v] = nd; prev[v] = u; }
                }
            }
            return (dist, prev);
        }

        private List<string> ReconstructPath(Dictionary<string, string?> prev, string target)
        {
            var path = new List<string>();
            string? cur = target;
            while (cur != null) { path.Add(cur); cur = prev[cur]; }
            path.Reverse();
            return path;
        }

        private double ShortestPath(string s, string t, out List<string> path)
        {
            var (dist, prev) = Dijkstra(s);
            path = ReconstructPath(prev, t);
            return dist[t];
        }

        private List<string> NearestNeighborTour(string start, IEnumerable<string> targets, string finish)
        {
            var unvisited = new HashSet<string>(targets);
            var tour = new List<string> { start };
            string current = start;

            while (unvisited.Count > 0)
            {
                string? best = null; double bestD = double.PositiveInfinity;
                var (dist, _) = Dijkstra(current);
                foreach (var c in unvisited)
                    if (dist[c] < bestD) { bestD = dist[c]; best = c; }

                if (best == null) break;
                tour.Add(best);
                unvisited.Remove(best);
                current = best;
            }
            tour.Add(finish);
            return tour;
        }

        // -------------------- BUTTON --------------------
        private void BtnFindRoute_Click(object sender, RoutedEventArgs e)
        {
            var targets = SelectedProductNodes().Distinct().ToList();
            if (targets.Count == 0)
            {
                MessageBox.Show("Lütfen en az bir ürün seçiniz.");
                return;
            }

            ClearRoute();
            DrawBaseGraph();

            var order = NearestNeighborTour(START, targets, FINISH);

            var fullPath = new List<string>();
            double total = 0.0;
            for (int i = 0; i < order.Count - 1; i++)
            {
                var s = order[i];
                var t = order[i + 1];
                double d = ShortestPath(s, t, out var p);

                DrawRoutePath(p);

                if (fullPath.Count > 0) p = p.Skip(1).ToList();
                fullPath.AddRange(p);
                total += d;
            }

            TxtBestRoute.Text = $"{string.Join(" → ", fullPath)}   |   Toplam ≈ {total:0}";

            foreach (var target in targets)
                FillSelectedNode(target);
        }

        private void DrawArrowMarker(Point a, Point b, double arrowLen = 16, double arrowWidth = 10)
        {
            // Yön vektörü
            double dx = b.X - a.X, dy = b.Y - a.Y;
            double len = Math.Sqrt(dx * dx + dy * dy);
            if (len < 1e-6) return;

            double ux = dx / len, uy = dy / len;               // birim yön vektörü
            double px = -uy, py = ux;                          // dik (perp) vektör

            // Ok ucunu segmentin orta noktasına yerleştiriyoruz
            var mid = new Point((a.X + b.X) / 2.0, (a.Y + b.Y) / 2.0);

            // Uç ve taban noktaları (küçük bir üçgen)
            var tip = new Point(mid.X + ux * (arrowLen / 2.0), mid.Y + uy * (arrowLen / 2.0));
            var baseC = new Point(mid.X - ux * (arrowLen / 2.0), mid.Y - uy * (arrowLen / 2.0));
            var left = new Point(baseC.X + px * (arrowWidth / 2.0), baseC.Y + py * (arrowWidth / 2.0));
            var right = new Point(baseC.X - px * (arrowWidth / 2.0), baseC.Y - py * (arrowWidth / 2.0));

            var poly = new System.Windows.Shapes.Polygon
            {
                Points = new PointCollection { tip, left, right },
                Fill = Brushes.Red,
                Stroke = Brushes.Red,
                StrokeThickness = 1
            };
            GraphCanvas.Children.Add(poly);
            _routeShapes.Add(poly); // ClearRoute() ile silinebilsin
        }

        // -------------------- Seçilen nodeu boya --------------------
        private void FillSelectedNode(string node, double innerRadius = 7)
        {
            if (!_pos.ContainsKey(node)) return;
            var p = _pos[node];

            var inner = new Ellipse
            {
                Width = innerRadius * 2,
                Height = innerRadius * 2,
                Fill = Brushes.Red,
                Stroke = Brushes.Black,
                StrokeThickness = 1
            };
            Canvas.SetLeft(inner, p.X - innerRadius);
            Canvas.SetTop(inner, p.Y - innerRadius);
            GraphCanvas.Children.Add(inner);
            _routeShapes.Add(inner); // ClearRoute() ile temizlensin
        }

        // -------------------- ZOOM: Mouse tekerleği --------------------
        private void GraphScroll_PreviewMouseWheel(object sender, System.Windows.Input.MouseWheelEventArgs e)
        {
            if ((System.Windows.Input.Keyboard.Modifiers & System.Windows.Input.ModifierKeys.Control) != 0)
            {
                // Ctrl + teker: zoom
                ZoomSlider.Value = Math.Clamp(ZoomSlider.Value + (e.Delta > 0 ? 0.1 : -0.1), ZoomSlider.Minimum, ZoomSlider.Maximum);
                e.Handled = true;
            }
            // Ctrl yoksa; normal kaydırma davranışı
        }

    }
}
