using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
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

        // 현재 모든 노트를 지정한 JSON 파일로 내보내기
        public void ExportToFile(string filePath)
        {
            var json = JsonSerializer.Serialize(_notes, new JsonSerializerOptions
            {
                WriteIndented = true
            });
            File.WriteAllText(filePath, json);
        }

        // JSON 파일에서 노트를 가져오기. replace=true면 전체 교체, false면 병합. 가져온 노트 수 반환
        public int ImportFromFile(string filePath, bool replace)
        {
            var json = File.ReadAllText(filePath);
            var imported = JsonSerializer.Deserialize<List<PostItNote>>(json) ?? new();

            if (replace)
            {
                _notes = imported;
            }
            else
            {
                var existingIds = new HashSet<string>(_notes.Select(n => n.Id));
                foreach (var note in imported)
                {
                    // ID가 비었거나 충돌하면 새 ID 부여 (병합 시 중복 방지)
                    if (string.IsNullOrEmpty(note.Id) || existingIds.Contains(note.Id))
                    {
                        note.Id = Guid.NewGuid().ToString();
                    }
                    existingIds.Add(note.Id);
                    _notes.Add(note);
                }
            }

            Save();
            return imported.Count;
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
