using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using PostItNotes.Models;

namespace PostItNotes.Services
{
    public class NoteService
    {
        private string _dataFilePath;
        private List<PostItNote> _notes = new();

        public NoteService(string dataDirectory)
        {
            Directory.CreateDirectory(dataDirectory);
            _dataFilePath = Path.Combine(dataDirectory, "notes.json");
            Load();
        }

        public void ChangeDataDirectory(string newDirectory)
        {
            Directory.CreateDirectory(newDirectory);
            _dataFilePath = Path.Combine(newDirectory, "notes.json");
            Load();
        }

        public List<PostItNote> GetAllNotes() => new List<PostItNote>(_notes);

        public PostItNote CreateNote(double x = 100, double y = 100, double width = 250, double height = 250)
        {
            var note = new PostItNote { X = x, Y = y, Width = width, Height = height };
            _notes.Add(note);
            Save();
            return note;
        }

        public void UpdateNote(PostItNote note)
        {
            var index = _notes.FindIndex(n => n.Id == note.Id);
            if (index >= 0)
            {
                note.ModifiedAt = DateTime.Now;
                _notes[index] = note;
                Save();
            }
        }

        public void DeleteNote(string id)
        {
            _notes.RemoveAll(n => n.Id == id);
            Save();
        }

        private void Load()
        {
            if (File.Exists(_dataFilePath))
            {
                try
                {
                    var json = File.ReadAllText(_dataFilePath);
                    _notes = JsonSerializer.Deserialize<List<PostItNote>>(json) ?? new();
                }
                catch
                {
                    _notes = new();
                }
            }
            else
            {
                _notes = new();
            }
        }

        private void Save()
        {
            var json = JsonSerializer.Serialize(_notes, new JsonSerializerOptions
            {
                WriteIndented = true
            });
            File.WriteAllText(_dataFilePath, json);
        }
    }
}
