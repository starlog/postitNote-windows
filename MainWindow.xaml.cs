using System;
using System.Collections.Generic;
using System.Windows;
using PostItNotes.Models;
using PostItNotes.Services;
using PostItNotes.Windows;

namespace PostItNotes
{
    public partial class MainWindow : Window
    {
        private readonly NoteService _noteService;
        private readonly Dictionary<string, NoteWindow> _noteWindows = new();

        public MainWindow()
        {
            InitializeComponent();
            var configService = new ConfigService();
            _noteService = new NoteService(configService.GetDataDirectory());
            Loaded += MainWindow_Loaded;
        }

        private void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            // 저장된 모든 노트 로드
            foreach (var note in _noteService.GetAllNotes())
            {
                OpenNoteWindow(note);
            }
            UpdateNoteCount();
        }

        private void NewNoteButton_Click(object sender, RoutedEventArgs e)
        {
            var random = new Random();
            var note = _noteService.CreateNote(
                random.Next(100, 500),
                random.Next(100, 400));
            OpenNoteWindow(note);
            UpdateNoteCount();
        }

        private void ExitButton_Click(object sender, RoutedEventArgs e)
        {
            System.Windows.Application.Current.Shutdown();
        }

        private void OpenNoteWindow(PostItNote note)
        {
            var window = new NoteWindow(note, _noteService);
            window.NoteClosed += OnNoteClosed;
            _noteWindows[note.Id] = window;
            window.Show();
        }

        private void OnNoteClosed(string noteId)
        {
            _noteWindows.Remove(noteId);
            UpdateNoteCount();
        }

        private void UpdateNoteCount()
        {
            var count = _noteService.GetAllNotes().Count;
            NoteCountText.Text = $"{count} note{(count != 1 ? "s" : "")}";
        }

        protected override void OnClosed(EventArgs e)
        {
            // 모든 노트 윈도우 닫기
            foreach (var window in _noteWindows.Values)
            {
                window.NoteClosed -= OnNoteClosed;
                window.Close();
            }
            base.OnClosed(e);
        }
    }
}
