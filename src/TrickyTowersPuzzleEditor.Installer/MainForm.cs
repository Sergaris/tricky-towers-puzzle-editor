using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace TrickyTowersPuzzleEditor.Installer
{
    /// <summary>RU/EN GUI. Test flags: --game DIR, --no-autodetect, --do install|uninstall, --snap FILE.png, --exit</summary>
    sealed class MainForm : Form
    {
        readonly string[] _args;
        readonly JsonElement _m;
        readonly int _appId;
        readonly string _modVersion;
        readonly string _gameExe;
        readonly string _folderName;
        public int ExitCode { get; private set; }

        string _gameDir;
        bool _busy;

        readonly Font _f = new Font("Segoe UI", 10f);
        readonly Font _fb = new Font("Segoe UI", 10f, FontStyle.Bold);
        readonly Font _fh = new Font("Segoe UI", 15f, FontStyle.Bold);

        Panel _pathDot;
        TextBox _path, _logBox;
        Label _buildLbl, _modLbl, _progLbl;
        Button _btnInstall, _btnRemove, _btnLog, _btnPick;
        ProgressBar _prog;

        static readonly Color Ok = Color.FromArgb(46, 160, 67);
        static readonly Color Bad = Color.FromArgb(207, 34, 46);
        static readonly Color Wait = Color.FromArgb(150, 150, 150);
        static readonly Color Warn = Color.FromArgb(210, 150, 0);

        public MainForm(string[] args)
        {
            _args = args;
            _m = Payload.Manifest().RootElement;
            _appId = _m.GetProperty("steamAppId").GetInt32();
            _modVersion = _m.GetProperty("modVersion").GetString();
            _gameExe = _m.GetProperty("gameExe").GetString();
            _folderName = _m.GetProperty("gameFolderName").GetString();
            Log.Info("Tricky Towers Puzzle Editor Setup GUI " + _modVersion + " (log: " + Log.PathOnDisk + ")");
            try
            {
                byte[] dll = Payload.Embedded("TrickyTowersPuzzleEditor.dll");
                Log.Info("bundled plugin sha256 " + Payload.Sha256(dll) + " (" + dll.Length + " bytes)");
            }
            catch { }
            BuildUi();
            Log.Line += (lvl, line) => UI(() => { _logBox.AppendText(line + Environment.NewLine); });
            Shown += async (_, _) => await OnShownAsync();
        }

        void BuildUi()
        {
            Text = UiText.T(
                "Puzzle Editor " + _modVersion + " — установка мода для Tricky Towers",
                "Puzzle Editor " + _modVersion + ": mod setup for Tricky Towers");
            Font = _f;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(780, 640);
            BackColor = Color.White;

            int x = 20, w = 740, y = 14;
            Add(new Label
            {
                Text = UiText.T(
                    "Tricky Towers Puzzle Editor: расстановка препятствий в Endless Puzzle",
                    "Tricky Towers Puzzle Editor: place Endless Puzzle obstacles yourself"),
                Font = _fh, Left = x, Top = y, Width = w, Height = 32
            });
            y += 36;
            Add(new Label
            {
                Left = x, Top = y, Width = w, Height = 150,
                BackColor = Color.FromArgb(245, 247, 250), Padding = new Padding(8),
                Text =
                    UiText.T(
                        "Ранняя тестовая сборка — в реальной игре ещё не проверена.\n\n",
                        "Early test build — not yet verified in the real game.\n\n") +
                    UiText.T("Что сделать:\n", "What to do:\n") +
                    UiText.T("  1. Закройте Tricky Towers.\n", "  1. Close Tricky Towers.\n") +
                    UiText.T("  2. Нажмите «Установить» (папка найдётся через Steam или укажите вручную).\n",
                        "  2. Press \"Install\" (folder is found via Steam, or pick it manually).\n") +
                    UiText.T("  3. Запустите игру через Steam. Проверьте BepInEx\\LogOutput.log.\n",
                        "  3. Start the game through Steam. Check BepInEx\\LogOutput.log.\n") +
                    UiText.T("Удаление — кнопка «Удалить»: снимается только то, что поставил этот Setup.",
                        "Uninstall removes only what this Setup installed.")
            });
            y += 160;

            Add(new Label { Text = UiText.T("Папка игры", "Game folder"), Font = _fb, Left = x, Top = y, Width = 300 });
            y += 24;
            _pathDot = Dot(x, y + 6);
            _path = new TextBox
            {
                Left = x + 24, Top = y + 2, Width = 520, ReadOnly = true, BackColor = Color.White,
                Text = UiText.T("поиск…", "searching…")
            };
            Add(_path);
            _btnPick = Btn(UiText.T("Выбрать папку…", "Choose folder…"), x + 556, y, 184, 30, (_, _) => PickFolder());
            y += 38;
            _buildLbl = Lbl(UiText.T("Версия игры: —", "Game version: —"), x + 24, y, w - 24, 40);
            y += 46;

            _modLbl = Lbl(UiText.T("Мод: —", "Mod: —"), x, y, w, 24);
            _modLbl.Font = _fb;
            y += 32;

            _btnInstall = Btn(UiText.T("Установить", "Install"), x, y, 300, 52, async (_, _) => await DoInstallAsync());
            _btnInstall.Font = new Font("Segoe UI", 13f, FontStyle.Bold);
            _btnInstall.BackColor = Color.FromArgb(46, 160, 67);
            _btnInstall.ForeColor = Color.White;
            _btnInstall.FlatStyle = FlatStyle.Flat;
            _btnRemove = Btn(UiText.T("Удалить", "Uninstall"), x + 312, y, 260, 52, async (_, _) => await DoRemoveAsync());
            _btnLog = Btn(UiText.T("Открыть лог", "Open log"), x + 584, y, 156, 52, (_, _) => OpenLog());
            y += 62;

            _prog = new ProgressBar { Left = x, Top = y, Width = w, Height = 22, Minimum = 0, Maximum = 100 };
            Add(_prog);
            y += 26;
            _progLbl = Lbl("", x, y, w, 22);
            y += 26;
            _logBox = new TextBox
            {
                Left = x, Top = y, Width = w, Height = 640 - y - 12,
                Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical,
                Font = new Font("Consolas", 8.5f), BackColor = Color.FromArgb(250, 250, 250)
            };
            Add(_logBox);
            SetButtons();
        }

        T Add<T>(T c) where T : Control { Controls.Add(c); return c; }
        Label Lbl(string t, int x, int y, int w, int h) => Add(new Label { Text = t, Left = x, Top = y, Width = w, Height = h });
        Button Btn(string t, int x, int y, int w, int h, EventHandler click)
        {
            Button b = Add(new Button { Text = t, Left = x, Top = y, Width = w, Height = h });
            b.Click += click;
            return b;
        }
        Panel Dot(int x, int y) => Add(new Panel { Left = x, Top = y, Width = 14, Height = 14, BackColor = Wait });
        void UI(Action a)
        {
            if (IsDisposed) return;
            if (InvokeRequired) BeginInvoke(a);
            else a();
        }

        string Arg(string n)
        {
            int i = Array.IndexOf(_args, n);
            return i >= 0 && i + 1 < _args.Length ? _args[i + 1] : null;
        }

        async Task OnShownAsync()
        {
            string dir = null;
            if (Arg("--game") is string g)
                dir = Steam.ResolveGameDir(g, _gameExe, _folderName) ?? g;
            else if (!_args.Contains("--no-autodetect"))
            {
                _path.Text = UiText.T("ищем игру в библиотеках Steam…", "looking for the game in the Steam libraries…");
                Steam.GameInstall found = await Task.Run(() =>
                {
                    try { return Steam.Find(_appId, _gameExe, _folderName); }
                    catch (Exception e) { Log.Warn("Steam search: " + e.Message); return null; }
                });
                dir = found?.Dir;
            }
            if (dir == null)
            {
                Log.Warn("Game not found automatically");
                _pathDot.BackColor = Bad;
                _path.Text = UiText.T(
                    "Игра не найдена автоматически. Нажмите «Выбрать папку…»",
                    "The game was not found automatically. Press \"Choose folder…\"");
                _buildLbl.Text = UiText.T(
                    "Укажите папку, где лежит TrickyTowers.exe. В Steam: ПКМ по Tricky Towers > Управление > Просмотреть локальные файлы.",
                    "Choose the folder that contains TrickyTowers.exe. In Steam: right-click Tricky Towers > Manage > Browse local files.");
            }
            else await SetGameDirAsync(dir);
            await RunTestScriptAsync();
        }

        void PickFolder()
        {
            using (var dlg = new FolderBrowserDialog
            {
                Description = UiText.T(
                    "Выберите папку Tricky Towers (там, где лежит TrickyTowers.exe)",
                    "Choose the Tricky Towers game folder (the one with TrickyTowers.exe)"),
                UseDescriptionForTitle = true,
                ShowNewFolderButton = false,
                SelectedPath = _gameDir ?? ""
            })
            {
                if (dlg.ShowDialog(this) == DialogResult.OK)
                    _ = SetGameDirAsync(dlg.SelectedPath);
            }
        }

        async Task SetGameDirAsync(string picked)
        {
            string dir = Steam.ResolveGameDir(picked, _gameExe, _folderName);
            _gameDir = null;
            SetButtons();
            if (dir == null)
            {
                _pathDot.BackColor = Bad;
                _path.Text = picked;
                _buildLbl.Text = UiText.T(
                    "В этой папке нет TrickyTowers.exe. Выберите …\\steamapps\\common\\Tricky Towers.",
                    "There is no TrickyTowers.exe in this folder. Choose …\\steamapps\\common\\Tricky Towers.");
                Log.Warn("Not a game folder: " + picked);
                return;
            }
            _gameDir = dir;
            _pathDot.BackColor = Ok;
            _path.Text = dir;
            string steamBuild = await Task.Run(() => Steam.BuildIdFor(dir, _appId));
            string target = _m.TryGetProperty("targetSteamBuildId", out JsonElement tb) ? tb.GetString() : null;
            if (!string.IsNullOrEmpty(target) && steamBuild != null && steamBuild != target)
            {
                _buildLbl.Text = UiText.T(
                    "Steam build " + steamBuild + " (целевой " + target + ") — ранняя тестовая сборка, в игре ещё не проверена.",
                    "Steam build " + steamBuild + " (target " + target + ") — early test build, not yet verified in-game.");
            }
            else
            {
                _buildLbl.Text = UiText.T(
                    "Папка ок" + (steamBuild != null ? " (Steam build " + steamBuild + ")" : "") + ". Ранняя тестовая сборка — в игре ещё не проверена.",
                    "Folder OK" + (steamBuild != null ? " (Steam build " + steamBuild + ")" : "") + ". Early test build — not yet verified in-game.");
            }
            Log.Info("Game folder: " + dir + " (acf buildid " + (steamBuild ?? "?") + ")");
            InstallOps.BepProbe bep = new Installer(dir, _m).ProbeBepInEx();
            Log.Info(bep.Message);
            if (bep.Presence == InstallOps.BepPresence.PresentX64)
            {
                _buildLbl.Text = (_buildLbl.Text ?? "") + "\n" + UiText.T(
                    "Внимание: найден BepInEx x64 — плагин 32-битной игры не загрузится.",
                    "Warning: BepInEx x64 detected — this 32-bit game plugin will not load.");
            }
            RefreshModState();
        }

        void RefreshModState()
        {
            if (_gameDir == null) { _modLbl.Text = UiText.T("Мод: —", "Mod: —"); SetButtons(); return; }
            InstallState st = new Installer(_gameDir, _m).LoadState();
            _modLbl.Text = st == null
                ? UiText.T("Мод: не установлен", "Mod: not installed")
                : UiText.T(
                    "Мод: установлен " + st.ModVersion + " (" + st.InstalledAt.ToString("dd.MM.yyyy HH:mm") + ")",
                    "Mod: " + st.ModVersion + " installed (" + st.InstalledAt.ToString("yyyy-MM-dd HH:mm") + ")");
            _btnInstall.Text = st == null
                ? UiText.T("Установить", "Install")
                : (st.ModVersion == _modVersion
                    ? UiText.T("Переустановить", "Reinstall")
                    : UiText.T("Обновить до " + _modVersion, "Update to " + _modVersion));
            SetButtons();
        }

        void SetButtons()
        {
            if (_btnInstall == null) return;
            bool installed = _gameDir != null && new Installer(_gameDir, _m).LoadState() != null;
            _btnInstall.Enabled = !_busy && _gameDir != null;
            _btnInstall.BackColor = _btnInstall.Enabled ? Color.FromArgb(46, 160, 67) : Color.FromArgb(180, 180, 180);
            _btnRemove.Enabled = !_busy && installed;
            _btnPick.Enabled = !_busy;
        }

        bool GameRunningGuard()
        {
            if (_gameDir == null || !new Installer(_gameDir, _m).GameRunning()) return false;
            Friendly(
                UiText.T("Игра сейчас запущена", "The game is running"),
                UiText.T("Закройте Tricky Towers и нажмите кнопку ещё раз.", "Close Tricky Towers and press the button again."));
            return true;
        }

        bool EnsureWritableOrElevate()
        {
            if (_gameDir == null) return false;
            if (Program.IsAdmin() || Installer.CanWrite(_gameDir)) return true;
            if (Quiet)
            {
                ExitCode = Program.Elevate(_args);
                Close();
                return false;
            }
            DialogResult r = MessageBox.Show(this,
                UiText.T(
                    "Нет прав на запись в папку игры. Запросить права администратора?",
                    "No write access to the game folder. Request administrator rights?"),
                UiText.T("Нужны права администратора", "Administrator rights needed"),
                MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (r != DialogResult.Yes) return false;
            ExitCode = Program.Elevate(_args);
            Close();
            return false;
        }

        async Task<bool> RunOpAsync(string title, Func<Installer, Action<int, string>, bool> op)
        {
            if (_gameDir == null || GameRunningGuard()) return false;
            if (!EnsureWritableOrElevate()) return false;
            _busy = true;
            SetButtons();
            _prog.Value = 0;
            _progLbl.Text = title + "…";
            var inst = new Installer(_gameDir, _m);
            void Progress(int p, string what) => UI(() =>
            {
                _prog.Value = Math.Clamp(p, 0, 100);
                _progLbl.Text = title + ": " + what + " (" + p + "%)";
            });
            bool ok;
            try
            {
                ok = await Task.Run(() => op(inst, Progress));
            }
            catch (UnauthorizedAccessException)
            {
                _busy = false;
                SetButtons();
                if (!Program.IsAdmin())
                {
                    if (EnsureWritableOrElevate()) { /* elevated path closes form */ }
                    return false;
                }
                Log.Err("Access denied even as administrator.");
                ok = false;
            }
            catch (Exception e)
            {
                Log.Err(e.ToString());
                ok = false;
            }
            _busy = false;
            RefreshModState();
            return ok;
        }

        async Task DoInstallAsync()
        {
            bool ok = await RunOpAsync(UiText.T("Установка", "Installing"), (i, p) => i.Install(p));
            if (ok)
            {
                _prog.Value = 100;
                _progLbl.Text = UiText.T(
                    "Готово! Запустите игру через Steam. Это ранняя тестовая сборка.",
                    "Done! Start the game through Steam. This is an early test build.");
                if (!Quiet)
                {
                    MessageBox.Show(this,
                        UiText.T(
                            "Мод установлен.\n\nЗапустите игру через Steam.\nПри проблемах пришлите BepInEx\\LogOutput.log.\n\nЭто ранняя тестовая сборка — в игре ещё не проверена.",
                            "The mod is installed.\n\nStart the game through Steam.\nIf something breaks, send BepInEx\\LogOutput.log.\n\nThis is an early test build — not yet verified in-game."),
                        UiText.T("Puzzle Editor — готово", "Puzzle Editor: done"),
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            else if (!_busy && !IsDisposed && Visible)
                Fail(UiText.T("Установка не удалась", "Installation failed"));
        }

        async Task DoRemoveAsync()
        {
            if (!Quiet && MessageBox.Show(this,
                    UiText.T("Удалить мод (только то, что поставил этот Setup)?",
                        "Remove the mod (only what this Setup installed)?"),
                    "Puzzle Editor", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;
            bool ok = await RunOpAsync(UiText.T("Удаление", "Removing"), (i, p) => i.Uninstall(p));
            if (ok)
            {
                _progLbl.Text = UiText.T("Мод удалён.", "Mod removed.");
                if (!Quiet)
                    MessageBox.Show(this,
                        UiText.T("Мод удалён. Существующий чужой BepInEx (если был) не трогали.",
                            "Mod removed. A pre-existing BepInEx (if any) was left alone."),
                        "Puzzle Editor", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            else if (!_busy && !IsDisposed && Visible)
                Fail(UiText.T("Удаление прошло не полностью", "Removal was incomplete"));
        }

        bool Quiet { get { return _args.Contains("--do"); } }

        void Fail(string what)
        {
            string last = _logBox.Lines.LastOrDefault(l => l.Contains("ERROR")) ?? "";
            _progLbl.Text = what + UiText.T(". Подробности — «Открыть лог».", ". Details: \"Open log\".");
            Friendly(what, UiText.T(
                last + "\n\nЕсли не получается — откройте лог и отправьте файл тому, кто помогает.\nЛог: " + Log.PathOnDisk,
                last + "\n\nIf it does not work, open the log and send the file to whoever helps you.\nLog: " + Log.PathOnDisk));
        }

        void Friendly(string title, string text)
        {
            Log.Warn(title + ": " + text.Replace('\n', ' '));
            if (!Quiet)
                MessageBox.Show(this, text, "Puzzle Editor — " + title, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            else
                _progLbl.Text = title + ": " + text.Split('\n')[0];
        }

        void OpenLog()
        {
            try
            {
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(
                    "explorer.exe", "/select,\"" + Log.PathOnDisk + "\"")
                { UseShellExecute = true });
            }
            catch
            {
                try
                {
                    System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(Log.PathOnDisk)
                    { UseShellExecute = true });
                }
                catch (Exception e)
                {
                    Friendly(UiText.T("Не удалось открыть лог", "Could not open the log"), Log.PathOnDisk + "\n" + e.Message);
                }
            }
        }

        public static void Crash(Exception e)
        {
            Log.Err("Unhandled: " + e);
            try
            {
                MessageBox.Show(
                    UiText.T(
                        "Непредвиденная ошибка:\n" + e?.Message + "\n\nЛог:\n" + Log.PathOnDisk,
                        "Unexpected error:\n" + e?.Message + "\n\nLog:\n" + Log.PathOnDisk),
                    UiText.T("Puzzle Editor — ошибка", "Puzzle Editor: error"),
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch { }
        }

        async Task RunTestScriptAsync()
        {
            string snap = Arg("--snap");
            int n = 0;
            async Task Snap(string tag)
            {
                if (snap == null) return;
                await Task.Delay(600);
                Refresh();
                string file = Path.Combine(
                    Path.GetDirectoryName(Path.GetFullPath(snap)) ?? ".",
                    Path.GetFileNameWithoutExtension(snap) + "-" + (n++) + "-" + tag + ".png");
                using (var bmp = new Bitmap(Width, Height))
                {
                    using (Graphics g = Graphics.FromImage(bmp))
                    {
                        try { g.CopyFromScreen(Bounds.Location, Point.Empty, Bounds.Size); }
                        catch { DrawToBitmap(bmp, new Rectangle(0, 0, Width, Height)); }
                    }
                    bmp.Save(file, System.Drawing.Imaging.ImageFormat.Png);
                }
                Log.Info("[test] snapshot " + file);
            }
            await Snap("start");
            string[] steps = (Arg("--do") ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries);
            foreach (string s in steps)
            {
                if (s == "install") { await DoInstallAsync(); ExitCode |= _btnRemove.Enabled ? 0 : 1; }
                else if (s == "uninstall") { await DoRemoveAsync(); ExitCode |= _btnRemove.Enabled ? 2 : 0; }
                await Snap(s);
            }
            if (_args.Contains("--exit"))
            {
                Log.Info("[test] exit code " + ExitCode);
                Close();
            }
        }
    }
}
