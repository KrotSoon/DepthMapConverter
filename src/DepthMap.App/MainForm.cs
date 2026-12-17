using System.Globalization;
using System.Text;
using DepthMap.Core.Geometry;
using DepthMap.Formats.Ply;
using DepthMap.Input;
using DepthMap.Pipeline;
using DepthMap.Processing.Meshing;
using DepthMap.Processing.Normals;
using DepthMap.Processing.Projection;
using DepthMap.Rendering;

namespace DepthMap.App;

// Главное окно программы
public sealed class MainForm : Form
{
    private static readonly CultureInfo Ru = CultureInfo.GetCultureInfo("ru-RU");

    private readonly MeshViewControl _view = new() { Dock = DockStyle.Fill };
    private readonly TextBox _info = new()
    {
        Dock = DockStyle.Fill, Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical,
        Font = new Font("Consolas", 9f), BackColor = SystemColors.Window,
    };
    private readonly ComboBox _projection = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 200 };
    private readonly NumericUpDown _focal = new() { Minimum = 1, Maximum = 100000, Value = 525, DecimalPlaces = 1, Width = 200 };
    private readonly NumericUpDown _maxJump = new() { Minimum = 0, Maximum = 100000, Value = 0, DecimalPlaces = 2, Width = 200 };
    private readonly CheckBox _fillPartial = new() { Text = "Достраивать неполные ячейки", Checked = true, AutoSize = true };
    private readonly ToolStripStatusLabel _status = new() { Spring = true, TextAlign = ContentAlignment.MiddleLeft };
    private readonly Dictionary<RenderMode, ToolStripMenuItem> _modeItems = new();
    private readonly Dictionary<LightingModel, ToolStripMenuItem> _lightItems = new();
    private readonly Dictionary<Keys, ToolStripMenuItem> _plainKeys = new();
    private ToolStripMenuItem _colorByDepthItem = null!, _axesItem = null!, _showBuiltItem = null!;

    private IDepthMapSource? _source;
    private ConversionResult? _result;
    private Mesh? _fileMesh;
    private string? _fileMeshPath;

    public MainForm()
    {
        Text = "DepthMapConverter — конвертация карты глубины в PLY (ЛР3, вариант 8)";
        ClientSize = new Size(1280, 800);
        StartPosition = FormStartPosition.CenterScreen;
        KeyPreview = true;

        _projection.Items.AddRange(["Ортографическая", "Перспективная (pinhole)"]);
        _projection.SelectedIndex = 0;
        _projection.SelectedIndexChanged += (_, _) => _focal.Enabled = _projection.SelectedIndex == 1;
        _focal.Enabled = false;

        var split = new SplitContainer
        {
            Dock = DockStyle.Fill, FixedPanel = FixedPanel.Panel2, SplitterWidth = 5,
        };
        split.Panel1.Controls.Add(_view);
        split.Panel2.Controls.Add(BuildSidePanel());

        Controls.Add(split);
        Controls.Add(BuildMenu());
        Controls.Add(new StatusStrip { Items = { _status } });
        Load += (_, _) => { split.SplitterDistance = Math.Max(200, split.Width - 340); };

        SetStatus("Откройте карту глубины (Файл → Открыть карту .dat) или сгенерируйте тестовую сферу.");
        UpdateInfo();
    }

    public MeshViewControl View => _view;

    // --- Построение интерфейса ---

    private MenuStrip BuildMenu()
    {
        var file = new ToolStripMenuItem("&Файл");
        file.DropDownItems.Add(Item("Открыть карту .dat…", Keys.Control | Keys.O, (_, _) => OpenDat()));
        file.DropDownItems.Add(Item("Сгенерировать сферу (в памяти)", Keys.Control | Keys.G, (_, _) => LoadSource(new SphereSource())));
        file.DropDownItems.Add(new ToolStripSeparator());
        file.DropDownItems.Add(Item("Экспорт в .ply…", Keys.Control | Keys.S, (_, _) => ExportPly()));
        file.DropDownItems.Add(Item("Открыть модель .ply для сравнения…", Keys.Control | Keys.P, (_, _) => OpenPly()));
        file.DropDownItems.Add(new ToolStripSeparator());
        file.DropDownItems.Add(Item("Сохранить снимок окна…", Keys.Control | Keys.Shift | Keys.S, (_, _) => SaveSnapshot()));
        file.DropDownItems.Add(new ToolStripSeparator());
        file.DropDownItems.Add(Item("Выход", Keys.Alt | Keys.F4, (_, _) => Close()));

        file.DropDownItems.Insert(0, Item("ЛР4 — открыть окно Canvas", Keys.Control | Keys.L, (_, _) =>
        {
            using var lab4 = new Lab4Form();
            lab4.ShowDialog(this);
        }));

        var view = new ToolStripMenuItem("&Вид");
        AddModeItem(view, "Облако точек", RenderMode.Points, Keys.D1);
        AddModeItem(view, "Каркас", RenderMode.Wireframe, Keys.D2);
        AddModeItem(view, "Оболочка", RenderMode.Solid, Keys.D3);
        view.DropDownItems.Add(new ToolStripSeparator());
        AddLightItem(view, "Без освещения", LightingModel.None);
        AddLightItem(view, "Освещение: Ламберт", LightingModel.Lambert);
        AddLightItem(view, "Освещение: Фонг–Блинн", LightingModel.BlinnPhong);
        view.DropDownItems.Add(new ToolStripSeparator());
        _colorByDepthItem = Item("Цвет по глубине", Keys.D, (_, _) =>
        {
            _view.Settings.ColorByDepth = !_view.Settings.ColorByDepth;
            SyncViewMenu();
        });
        _axesItem = Item("Оси координат", Keys.A, (_, _) =>
        {
            _view.Settings.ShowAxes = !_view.Settings.ShowAxes;
            SyncViewMenu();
        });
        view.DropDownItems.Add(_colorByDepthItem);
        view.DropDownItems.Add(_axesItem);
        view.DropDownItems.Add(new ToolStripSeparator());
        _showBuiltItem = Item("Показывать модель из карты", Keys.F5, (_, _) => ShowBuiltMesh());
        view.DropDownItems.Add(_showBuiltItem);
        view.DropDownItems.Add(Item("Вернуть камеру", Keys.R, (_, _) => ResetCamera()));

        var help = new ToolStripMenuItem("&Справка");
        help.DropDownItems.Add(Item("Управление и о программе", Keys.F1, (_, _) => ShowAbout()));

        var menu = new MenuStrip();
        menu.Items.AddRange([file, view, help]);
        SyncViewMenu();
        return menu;
    }

    private Control BuildSidePanel()
    {
        var rebuild = new Button { Text = "Перестроить модель", AutoSize = true, Padding = new Padding(6, 2, 6, 2) };
        rebuild.Click += (_, _) => Rebuild(resetCamera: false);

        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, Padding = new Padding(8) };
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var settings = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.TopDown, AutoSize = true, WrapContents = false, Dock = DockStyle.Top,
        };
        settings.Controls.Add(Caption("Параметры построения"));
        settings.Controls.Add(new Label { Text = "Проекция:", AutoSize = true });
        settings.Controls.Add(_projection);
        settings.Controls.Add(new Label { Text = "Фокусное расстояние f, пикс.:", AutoSize = true });
        settings.Controls.Add(_focal);
        settings.Controls.Add(new Label { Text = "Макс. перепад глубины (0 — нет):", AutoSize = true });
        settings.Controls.Add(_maxJump);
        settings.Controls.Add(_fillPartial);
        settings.Controls.Add(rebuild);
        settings.Controls.Add(Caption("Сведения"));

        layout.Controls.Add(settings, 0, 0);
        layout.Controls.Add(_info, 0, 1);
        return layout;
    }

    private Label Caption(string text) => new()
    {
        Text = text, AutoSize = true, Font = new Font(Font.FontFamily, Font.Size + 1, FontStyle.Bold),
        Margin = new Padding(0, 8, 0, 4),
    };

    private ToolStripMenuItem Item(string text, Keys keys, EventHandler onClick)
    {
        var item = new ToolStripMenuItem(text, null, onClick);
        bool hasModifier = (keys & (Keys.Control | Keys.Alt)) != 0;
        bool isFunctionKey = keys is >= Keys.F1 and <= Keys.F12;
        if (hasModifier || isFunctionKey)
        {
            item.ShortcutKeys = keys;
        }
        else
        {
            item.ShortcutKeyDisplayString = keys.ToString().Replace("D", "", StringComparison.Ordinal) is { Length: > 0 } s && keys is >= Keys.D0 and <= Keys.D9 ? s : keys.ToString();
            _plainKeys[keys] = item;
        }
        return item;
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Modifiers == Keys.None && _plainKeys.TryGetValue(e.KeyCode, out ToolStripMenuItem? item)
            && ActiveControl is not (TextBoxBase or NumericUpDown or ComboBox))
        {
            item.PerformClick();
            e.Handled = true;
        }
    }

    private void AddModeItem(ToolStripMenuItem parent, string text, RenderMode mode, Keys key)
    {
        var item = Item(text, key, (_, _) => { _view.Settings.Mode = mode; SyncViewMenu(); });
        _modeItems[mode] = item;
        parent.DropDownItems.Add(item);
    }

    private void AddLightItem(ToolStripMenuItem parent, string text, LightingModel model)
    {
        var item = new ToolStripMenuItem(text, null, (_, _) => { _view.Settings.Lighting = model; SyncViewMenu(); });
        _lightItems[model] = item;
        parent.DropDownItems.Add(item);
    }

    private void SyncViewMenu()
    {
        foreach (var (mode, item) in _modeItems) item.Checked = _view.Settings.Mode == mode;
        foreach (var (model, item) in _lightItems) item.Checked = _view.Settings.Lighting == model;
        if (_colorByDepthItem is not null) _colorByDepthItem.Checked = _view.Settings.ColorByDepth;
        if (_axesItem is not null) _axesItem.Checked = _view.Settings.ShowAxes;
        _view.Invalidate();
    }

    // --- Действия ---

    public void LoadSource(IDepthMapSource source)
    {
        _source = source;
        _fileMesh = null;
        _fileMeshPath = null;
        Rebuild(resetCamera: true);
    }

    public void LoadPly(string path)
    {
        RunSafely(() =>
        {
            _fileMesh = PlyImporter.Load(path);
            if (!_fileMesh.HasNormals && _fileMesh.Vertices.Count > 0) NormalCalculator.Apply(_fileMesh);
            _fileMeshPath = path;
            _view.ShowMesh(_fileMesh, resetCamera: _result is null);
            SetStatus($"Показана модель из файла {Path.GetFileName(path)}. F5 — вернуться к модели из карты.");
            UpdateInfo();
        });
    }

    private void OpenDat()
    {
        using var dialog = new OpenFileDialog
        {
            Title = "Открыть карту глубины", Filter = "Карта глубины (*.dat)|*.dat|Все файлы (*.*)|*.*",
        };
        if (dialog.ShowDialog(this) == DialogResult.OK) LoadSource(new DatFileSource(dialog.FileName));
    }

    private void OpenPly()
    {
        using var dialog = new OpenFileDialog
        {
            Title = "Открыть модель PLY", Filter = "Polygon File Format (*.ply)|*.ply|Все файлы (*.*)|*.*",
        };
        if (dialog.ShowDialog(this) == DialogResult.OK) LoadPly(dialog.FileName);
    }

    private void Rebuild(bool resetCamera)
    {
        if (_source is null) { SetStatus("Источник карты не выбран."); return; }

        RunSafely(() =>
        {
            var pipeline = new ConversionPipeline(CreateProjection(), CreateOptions());
            _result = pipeline.Run(_source);
            _view.ShowMesh(_result.Mesh, resetCamera);
            SetStatus($"{_result.SourceDescription}: построено {_result.Mesh.Vertices.Count} вершин, " +
                      $"{_result.Mesh.Polygons.Count} граней.");
            UpdateInfo();
        });
    }

    private void ExportPly()
    {
        if (_result is null) { SetStatus("Сначала постройте модель."); return; }

        string defaultName = _source is DatFileSource dat
            ? Path.GetFileNameWithoutExtension(dat.Path) + ".ply"
            : "model.ply";
        using var dialog = new SaveFileDialog
        {
            Title = "Экспорт модели", Filter = "Polygon File Format ASCII (*.ply)|*.ply", FileName = defaultName,
        };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        ExportTo(dialog.FileName);
    }

    public void ExportTo(string path)
    {
        if (_result is null) return;
        RunSafely(() =>
        {
            var pipeline = new ConversionPipeline(CreateProjection(), CreateOptions());
            TimeSpan time = pipeline.Export(_result, new PlyExporter(), path);
            _fileMesh = PlyImporter.Load(path);
            _fileMeshPath = path;
            SetStatus($"Сохранено: {path} ({new FileInfo(path).Length / 1024} КБ, {time.TotalMilliseconds:F0} мс). " +
                      "Файл загружен для сравнения.");
            UpdateInfo();
        });
    }

    private void ShowBuiltMesh()
    {
        if (_result is null) return;
        _view.ShowMesh(_result.Mesh, resetCamera: false);
        SetStatus("Показана модель, построенная из карты глубины.");
    }

    private void ResetCamera()
    {
        Mesh? mesh = _result?.Mesh ?? _fileMesh;
        if (mesh is null || mesh.Vertices.Count == 0) return;
        var (min, max) = mesh.GetBounds();
        _view.Camera.Frame(new(min.X, min.Y, min.Z), new(max.X, max.Y, max.Z));
        _view.Invalidate();
    }

    private void SaveSnapshot()
    {
        using var dialog = new SaveFileDialog
        {
            Title = "Сохранить снимок", Filter = "PNG (*.png)|*.png", FileName = "snapshot.png",
        };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        RunSafely(() =>
        {
            using Bitmap image = _view.CaptureImage();
            image.Save(dialog.FileName, System.Drawing.Imaging.ImageFormat.Png);
            SetStatus("Снимок сохранён: " + dialog.FileName);
        });
    }

    private void ShowAbout() => MessageBox.Show(this,
        "Конвертация карты глубины в трёхмерную оболочку (формат PLY ASCII).\n\n" +
        "Мышь: левая кнопка — вращение, правая — сдвиг, колесо — масштаб.\n" +
        "1 / 2 / 3 — точки / каркас / оболочка, D — цвет по глубине, A — оси, R — вернуть камеру.\n" +
        "Ctrl+O — открыть .dat, Ctrl+G — сфера, Ctrl+S — экспорт, Ctrl+P — открыть .ply, F5 — модель из карты.\n\n" +
        _view.GlInfo,
        "О программе", MessageBoxButtons.OK, MessageBoxIcon.Information);

    // --- Вспомогательное ---

    private IProjection CreateProjection() => _projection.SelectedIndex == 1
        ? new PinholeProjection((double)_focal.Value, (double)_focal.Value)
        : new OrthographicProjection();

    private MeshBuilderOptions CreateOptions() => new()
    {
        MaxDepthJump = _maxJump.Value == 0 ? double.PositiveInfinity : (double)_maxJump.Value,
        FillPartialCells = _fillPartial.Checked,
    };

    private void UpdateInfo()
    {
        var sb = new StringBuilder();
        if (_result is { } r)
        {
            var s = r.Statistics;
            sb.AppendLine("КАРТА ГЛУБИНЫ");
            sb.AppendLine($"  Источник:  {r.SourceDescription}");
            sb.AppendLine($"  Размер:    {s.Height} × {s.Width}");
            sb.AppendLine(string.Create(Ru, $"  Объект:    {s.ObjectSamples} отсч. ({s.ObjectPercent:F1} %)"));
            sb.AppendLine(string.Create(Ru, $"  Глубина:   {s.MinDepth:F4} … {s.MaxDepth:F4}"));
            sb.AppendLine(string.Create(Ru, $"  Средняя:   {s.MeanDepth:F4}"));
            sb.AppendLine();
            sb.AppendLine("ПОЛИГОНАЛЬНАЯ МОДЕЛЬ");
            sb.AppendLine($"  Вершин:    {r.Mesh.Vertices.Count}");
            sb.AppendLine($"  Граней:    {r.Mesh.Polygons.Count}");
            if (r.Mesh.Vertices.Count > 0)
            {
                var (min, max) = r.Mesh.GetBounds();
                sb.AppendLine(string.Create(Ru, $"  X: {min.X:F2} … {max.X:F2}"));
                sb.AppendLine(string.Create(Ru, $"  Y: {min.Y:F2} … {max.Y:F2}"));
                sb.AppendLine(string.Create(Ru, $"  Z: {min.Z:F4} … {max.Z:F4}"));
            }
            sb.AppendLine();
            sb.AppendLine("ВРЕМЯ ЭТАПОВ");
            foreach (var (stage, duration) in r.StageTimes)
                sb.AppendLine(string.Create(Ru, $"  {stage}: {duration.TotalMilliseconds:F1} мс"));
        }

        if (_fileMesh is not null)
        {
            sb.AppendLine();
            sb.AppendLine("МОДЕЛЬ ИЗ ФАЙЛА");
            sb.AppendLine($"  {Path.GetFileName(_fileMeshPath)}");
            sb.AppendLine($"  Вершин: {_fileMesh.Vertices.Count}, граней: {_fileMesh.Polygons.Count}");
            if (_result is not null)
            {
                MeshComparison c = MeshComparison.Compare(_result.Mesh, _fileMesh);
                sb.AppendLine($"  Совпало вершин: {c.IdenticalVertices} из {c.VertexCountA}");
                sb.AppendLine($"  Совпало граней: {c.IdenticalPolygons} из {c.PolygonCountA}");
                sb.AppendLine(string.Create(CultureInfo.InvariantCulture, $"  Макс. отклонение: {c.MaxDeviation:E3}"));
                sb.AppendLine(c.IsExactMatch ? "  ИТОГ: файл совпадает с моделью без потерь" : "  ИТОГ: есть расхождения");
            }
        }

        if (sb.Length == 0) sb.AppendLine("Модель не загружена.");
        _info.Text = sb.ToString();
    }

    private void SetStatus(string text) => _status.Text = text;

    private void RunSafely(Action action)
    {
        Cursor = Cursors.WaitCursor;
        try
        {
            action();
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException
                                       or ArgumentException or InvalidOperationException)
        {
            SetStatus("Ошибка: " + ex.Message);
            MessageBox.Show(this, ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            Cursor = Cursors.Default;
        }
    }
}
