using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using PostItNotes.Models;
using PostItNotes.Services;

namespace PostItNotes.Windows
{
    public partial class NoteWindow : Window
    {
        private readonly PostItNote _note;
        private readonly NoteService _noteService;
        public event Action<string>? NoteClosed;
        public event Action? NewNoteRequested;

        public NoteWindow(PostItNote note, NoteService noteService)
        {
            InitializeComponent();
            _note = note;
            _noteService = noteService;

            // 노트 데이터 로드
            Left = _note.X;
            Top = _note.Y;
            Width = _note.Width;
            Height = _note.Height;
            TitleTextBox.Text = _note.Title;
            ContentTextBox.Text = _note.Content;
            SetColor(_note.Color);

            // 이벤트 핸들러 등록
            LocationChanged += NoteWindow_LocationChanged;
            SizeChanged += NoteWindow_SizeChanged;
        }

        private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ClickCount == 1)
            {
                DragMove();
            }
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            _noteService.DeleteNote(_note.Id);
            NoteClosed?.Invoke(_note.Id);
            Close();
        }

        private void ColorButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is System.Windows.Controls.Button btn && btn.Tag is string color)
            {
                SetColor(color);
                _note.Color = color;
                _noteService.UpdateNote(_note);
            }
        }

        private void SetColor(string color)
        {
            try
            {
                MainBorder.Background = new SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(color));
            }
            catch
            {
                MainBorder.Background = new SolidColorBrush(Colors.LightYellow);
            }
        }

        private void TitleTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            _note.Title = TitleTextBox.Text;
            _noteService.UpdateNote(_note);
        }

        private void ContentTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            _note.Content = ContentTextBox.Text;
            _noteService.UpdateNote(_note);
        }

        private void NewNoteButton_Click(object sender, RoutedEventArgs e)
        {
            NewNoteRequested?.Invoke();
        }

        private void NoteWindow_LocationChanged(object? sender, EventArgs e)
        {
            _note.X = Left;
            _note.Y = Top;
            _noteService.UpdateNote(_note);
        }

        private void NoteWindow_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            _note.Width = Width;
            _note.Height = Height;
            _noteService.UpdateNote(_note);
        }
    }
}
