using System;
using System.Collections.Generic;
using System.Drawing;
using System.Threading;
using System.Windows;
using PostItNotes.Models;
using PostItNotes.Services;
using PostItNotes.Windows;
using Forms = System.Windows.Forms;
using Application = System.Windows.Application;

namespace PostItNotes
{
    public partial class App : Application
    {
        private Forms.NotifyIcon? _trayIcon;
        private ConfigService? _configService;
        private NoteService? _noteService;
        private GlobalHotkeyService? _hotkeyService;
        private readonly Dictionary<string, NoteWindow> _noteWindows = new();
        private bool _notesVisible = true;

        // 단일 인스턴스 보장용 뮤텍스 (앱 수명 동안 유지)
        private Mutex? _singleInstanceMutex;

        private void Application_Startup(object sender, StartupEventArgs e)
        {
            // 이미 실행 중인 인스턴스가 있으면 두 번째 인스턴스는 즉시 종료
            _singleInstanceMutex = new Mutex(true, "PostItNotes_SingleInstance_Mutex", out bool createdNew);
            if (!createdNew)
            {
                _singleInstanceMutex.Dispose();
                _singleInstanceMutex = null;
                Shutdown();
                return;
            }

            _configService = new ConfigService();
            _noteService = new NoteService(_configService.GetDataDirectory());

            // 트레이 아이콘 생성
            _trayIcon = new Forms.NotifyIcon
            {
                Icon = CreateIcon(),
                Visible = true,
                Text = "PostIt Notes"
            };

            // 컨텍스트 메뉴 생성
            var contextMenu = new Forms.ContextMenuStrip();

            var newNoteItem = new Forms.ToolStripMenuItem("New Note");
            newNoteItem.Click += (s, args) => CreateNewNote();

            var showNotesItem = new Forms.ToolStripMenuItem("Show Notes");
            showNotesItem.Click += (s, args) => ShowAllNotes();

            var hideNotesItem = new Forms.ToolStripMenuItem("Hide Notes");
            hideNotesItem.Click += (s, args) => HideAllNotes();

            var gatherNotesItem = new Forms.ToolStripMenuItem("Gather All into Display");
            gatherNotesItem.Click += (s, args) => GatherAllIntoDisplay();

            var separator1 = new Forms.ToolStripSeparator();

            var configItem = new Forms.ToolStripMenuItem("Data Folder...");
            configItem.Click += (s, args) => OpenConfig();

            var exportItem = new Forms.ToolStripMenuItem("Export Notes...");
            exportItem.Click += (s, args) => ExportNotes();

            var importItem = new Forms.ToolStripMenuItem("Import Notes...");
            importItem.Click += (s, args) => ImportNotes();

            var hotkeyItem = new Forms.ToolStripMenuItem("Hotkey Settings...");
            hotkeyItem.Click += (s, args) => OpenHotkeySettings();

            var separator2 = new Forms.ToolStripSeparator();

            var exitItem = new Forms.ToolStripMenuItem("Exit");
            exitItem.Click += (s, args) => Shutdown();

            contextMenu.Items.Add(newNoteItem);
            contextMenu.Items.Add(showNotesItem);
            contextMenu.Items.Add(hideNotesItem);
            contextMenu.Items.Add(gatherNotesItem);
            contextMenu.Items.Add(separator1);
            contextMenu.Items.Add(configItem);
            contextMenu.Items.Add(exportItem);
            contextMenu.Items.Add(importItem);
            contextMenu.Items.Add(hotkeyItem);
            contextMenu.Items.Add(separator2);
            contextMenu.Items.Add(exitItem);

            _trayIcon.ContextMenuStrip = contextMenu;

            // 트레이 아이콘 더블클릭으로 새 노트 생성
            _trayIcon.DoubleClick += (s, args) => CreateNewNote();

            // 전역 핫키 서비스 초기화
            _hotkeyService = new GlobalHotkeyService();
            _hotkeyService.Initialize();
            _hotkeyService.HotkeyPressed += ToggleNotesVisibility;
            RegisterConfiguredHotkey();

            // 저장된 노트 로드
            foreach (var note in _noteService.GetAllNotes())
            {
                OpenNoteWindow(note);
            }
        }

        private void RegisterConfiguredHotkey()
        {
            if (_configService == null || _hotkeyService == null) return;

            var hotkeyConfig = _configService.GetHotkeyConfig();
            if (hotkeyConfig.Enabled)
            {
                _hotkeyService.RegisterHotkey(hotkeyConfig.Modifiers, hotkeyConfig.Key);
            }
        }

        private void ToggleNotesVisibility()
        {
            if (_notesVisible)
            {
                HideAllNotes();
            }
            else
            {
                ShowAllNotes();
            }
            _notesVisible = !_notesVisible;
        }

        private void OpenHotkeySettings()
        {
            if (_configService == null || _hotkeyService == null) return;

            var config = _configService.GetHotkeyConfig();
            var window = new HotkeySettingsWindow(config.Modifiers, config.Key, config.Enabled);
            window.ShowDialog();

            if (window.Saved)
            {
                _configService.SetHotkeyConfig(window.ResultModifiers, window.ResultKey, window.ResultEnabled);

                _hotkeyService.UnregisterCurrentHotkey();
                if (window.ResultEnabled)
                {
                    if (!_hotkeyService.RegisterHotkey(window.ResultModifiers, window.ResultKey))
                    {
                        Forms.MessageBox.Show(
                            "Failed to register hotkey. It may be in use by another application.",
                            "Hotkey Error",
                            Forms.MessageBoxButtons.OK,
                            Forms.MessageBoxIcon.Warning);
                    }
                }
            }
        }

        private Icon CreateIcon()
        {
            // 32x32 노란색 포스트잇 아이콘 생성
            var bitmap = new Bitmap(32, 32);
            using (var g = Graphics.FromImage(bitmap))
            {
                g.Clear(Color.Transparent);
                using (var brush = new SolidBrush(Color.FromArgb(255, 255, 136)))
                {
                    g.FillRectangle(brush, 2, 2, 28, 28);
                }
                using (var pen = new Pen(Color.FromArgb(180, 180, 180), 1))
                {
                    g.DrawRectangle(pen, 2, 2, 27, 27);
                }
                // 줄 무늬 추가
                using (var pen = new Pen(Color.FromArgb(220, 220, 100), 1))
                {
                    g.DrawLine(pen, 6, 10, 26, 10);
                    g.DrawLine(pen, 6, 16, 26, 16);
                    g.DrawLine(pen, 6, 22, 26, 22);
                }
            }
            return Icon.FromHandle(bitmap.GetHicon());
        }

        private void CreateNewNote()
        {
            if (_noteService == null) return;

            double x = 100, y = 100, width = 250, height = 250;

            // 마지막 노트가 있으면 그 위치/크기 참조
            if (_noteWindows.Count > 0)
            {
                NoteWindow? lastWindow = null;
                foreach (var w in _noteWindows.Values)
                {
                    lastWindow = w;
                }
                if (lastWindow != null)
                {
                    x = lastWindow.Left - 20;
                    y = lastWindow.Top - 20;
                    width = lastWindow.Width;
                    height = lastWindow.Height;
                }
            }

            var note = _noteService.CreateNote(x, y, width, height);
            OpenNoteWindow(note);
        }

        private void OpenNoteWindow(PostItNote note)
        {
            if (_noteService == null) return;

            var window = new NoteWindow(note, _noteService);
            window.NoteClosed += OnNoteClosed;
            window.NewNoteRequested += CreateNewNote;
            _noteWindows[note.Id] = window;
            window.Show();
        }

        private void OnNoteClosed(string noteId)
        {
            _noteWindows.Remove(noteId);
        }

        private void ShowAllNotes()
        {
            foreach (var window in _noteWindows.Values)
            {
                window.Show();
                window.WindowState = WindowState.Normal;
            }
        }

        private void HideAllNotes()
        {
            foreach (var window in _noteWindows.Values)
            {
                window.Hide();
            }
        }

        private void GatherAllIntoDisplay()
        {
            if (_noteWindows.Count == 0) return;

            // 기본 화면의 보이는 작업 영역 (작업 표시줄 제외)
            var area = SystemParameters.WorkArea;

            const double margin = 20;   // 화면 가장자리 여백
            const double gap = 10;      // 노트 사이 간격

            // 좌측 상단부터 가로로 한 장씩 나열, 화면 폭을 넘으면 다음 줄로
            double x = area.Left + margin;
            double y = area.Top + margin;
            double rowHeight = 0;

            foreach (var window in _noteWindows.Values)
            {
                // 숨겨져 있거나 최소화된 노트를 다시 보이게 함
                window.Show();
                if (window.WindowState == WindowState.Minimized)
                {
                    window.WindowState = WindowState.Normal;
                }

                // 현재 줄에 들어갈 자리가 없으면 다음 줄로 줄바꿈
                if (x + window.Width > area.Right - margin && x > area.Left + margin)
                {
                    x = area.Left + margin;
                    y += rowHeight + gap;
                    rowHeight = 0;
                }

                window.Left = x;
                window.Top = y;
                window.Activate();

                x += window.Width + gap;
                rowHeight = Math.Max(rowHeight, window.Height);
            }

            _notesVisible = true;
        }

        private void OpenConfig()
        {
            if (_configService == null || _noteService == null) return;

            using var dialog = new Forms.FolderBrowserDialog
            {
                Description = "Select folder for note data storage",
                SelectedPath = _configService.GetDataDirectory(),
                ShowNewFolderButton = true
            };

            if (dialog.ShowDialog() == Forms.DialogResult.OK)
            {
                var newPath = dialog.SelectedPath;
                _configService.SetDataDirectory(newPath);

                // 새 디렉토리에서 노트 로드
                _noteService.ChangeDataDirectory(newPath);
                ReloadNoteWindows();

                Forms.MessageBox.Show(
                    $"Data directory changed to:\n{newPath}",
                    "Config",
                    Forms.MessageBoxButtons.OK,
                    Forms.MessageBoxIcon.Information);
            }
        }

        private void ExportNotes()
        {
            if (_noteService == null) return;

            using var dialog = new Forms.SaveFileDialog
            {
                Filter = "JSON files (*.json)|*.json|All files (*.*)|*.*",
                FileName = "postit-notes-export.json",
                Title = "Export Notes"
            };

            if (dialog.ShowDialog() == Forms.DialogResult.OK)
            {
                try
                {
                    _noteService.ExportToFile(dialog.FileName);
                    var count = _noteService.GetAllNotes().Count;
                    Forms.MessageBox.Show(
                        $"Exported {count} note(s) to:\n{dialog.FileName}",
                        "Export",
                        Forms.MessageBoxButtons.OK,
                        Forms.MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    Forms.MessageBox.Show(
                        $"Failed to export notes:\n{ex.Message}",
                        "Export Error",
                        Forms.MessageBoxButtons.OK,
                        Forms.MessageBoxIcon.Error);
                }
            }
        }

        private void ImportNotes()
        {
            if (_noteService == null) return;

            using var dialog = new Forms.OpenFileDialog
            {
                Filter = "JSON files (*.json)|*.json|All files (*.*)|*.*",
                Title = "Import Notes",
                CheckFileExists = true
            };

            if (dialog.ShowDialog() != Forms.DialogResult.OK) return;

            // 기존 노트 처리 방식 선택: 예=전체 교체, 아니오=병합, 취소=중단
            var choice = Forms.MessageBox.Show(
                "Replace all existing notes with the imported file?\n\n" +
                "Yes = Replace all\nNo = Merge (add imported notes)\nCancel = Abort",
                "Import",
                Forms.MessageBoxButtons.YesNoCancel,
                Forms.MessageBoxIcon.Question);

            if (choice == Forms.DialogResult.Cancel) return;
            bool replace = choice == Forms.DialogResult.Yes;

            try
            {
                int count = _noteService.ImportFromFile(dialog.FileName, replace);
                ReloadNoteWindows();
                Forms.MessageBox.Show(
                    $"Imported {count} note(s) ({(replace ? "replaced all" : "merged")}).",
                    "Import",
                    Forms.MessageBoxButtons.OK,
                    Forms.MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                Forms.MessageBox.Show(
                    $"Failed to import notes:\n{ex.Message}",
                    "Import Error",
                    Forms.MessageBoxButtons.OK,
                    Forms.MessageBoxIcon.Error);
            }
        }

        // 모든 노트 윈도우를 닫고 NoteService의 현재 노트로 다시 연다
        private void ReloadNoteWindows()
        {
            if (_noteService == null) return;

            foreach (var window in _noteWindows.Values)
            {
                window.NoteClosed -= OnNoteClosed;
                window.Close();
            }
            _noteWindows.Clear();

            foreach (var note in _noteService.GetAllNotes())
            {
                OpenNoteWindow(note);
            }
        }

        private void Application_Exit(object sender, ExitEventArgs e)
        {
            // 핫키 서비스 정리
            _hotkeyService?.Dispose();

            // 트레이 아이콘 정리
            if (_trayIcon != null)
            {
                _trayIcon.Visible = false;
                _trayIcon.Dispose();
            }

            // 단일 인스턴스 뮤텍스 해제
            if (_singleInstanceMutex != null)
            {
                _singleInstanceMutex.ReleaseMutex();
                _singleInstanceMutex.Dispose();
                _singleInstanceMutex = null;
            }
        }
    }
}
