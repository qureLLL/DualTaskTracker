using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;
using DualTaskTracker.Models;

namespace DualTaskTracker.Services
{
    public class DataManager
    {
        private readonly string _filePath = "data.json";
        public AppData Data { get; private set; } = new AppData();

        public DataManager()
        {
            LoadData();
            CheckAndResetForNewDay();
        }

        public void LoadData()
        {
            if (File.Exists(_filePath))
            {
                try
                {
                    string json = File.ReadAllText(_filePath);
                    if (string.IsNullOrWhiteSpace(json))
                    {
                        ResetToDefaultData();
                        return;
                    }
                    Data = JsonSerializer.Deserialize<AppData>(json) ?? new AppData();
                }
                catch
                {
                    try { File.Copy(_filePath, $"{_filePath}.bak", true); } catch { }
                    ResetToDefaultData();
                }
            }
            else
            {
                ResetToDefaultData();
            }
        }

        private void ResetToDefaultData()
        {
            Data = new AppData();
            SeedInitialData();
            SaveData();
        }

        public void SaveData()
        {
            var options = new JsonSerializerOptions
            {
                WriteIndented = true,
                Encoder = JavaScriptEncoder.Create(UnicodeRanges.BasicLatin, UnicodeRanges.Cyrillic)
            };
            string json = JsonSerializer.Serialize(Data, options);
            File.WriteAllText(_filePath, json);
        }

        private void CheckAndResetForNewDay()
        {
            if (Data.LastOpenedDate.Date < DateTime.Today)
            {
                foreach (var task in Data.Tasks)
                {
                    task.IsCompleted = false;
                    task.Date = DateTime.Today;
                }
                Data.LastOpenedDate = DateTime.Today;
                SaveData();
            }
        }

        public void AddTask(string title, TaskOwner owner, TaskPriority priority = TaskPriority.Normal)
        {
            if (string.IsNullOrWhiteSpace(title))
                return;

            Data.Tasks.Add(new TaskItem
            {
                Title = title.Trim(),
                Owner = owner,
                Priority = priority,
                IsCompleted = false,
                Date = DateTime.Today
            });

            SaveData();
        }

        public void RemoveTask(Guid id)
        {
            Data.Tasks.RemoveAll(t => t.Id == id);
            SaveData();
        }

        public void ClearCompletedTasks()
        {
            Data.Tasks.RemoveAll(t => t.IsCompleted);
            SaveData();
        }

        public void CompleteAllTasks()
        {
            foreach (var task in Data.Tasks)
            {
                task.IsCompleted = true;
            }
            SaveData();
        }

        public IEnumerable<TaskItem> GetFilteredTasks(TaskOwner owner, TaskFilterState filter)
        {
            var query = Data.Tasks.Where(t => t.Owner == owner || t.Owner == TaskOwner.Shared);
            return filter switch
            {
                TaskFilterState.ActiveOnly => query.Where(t => !t.IsCompleted),
                TaskFilterState.CompletedOnly => query.Where(t => t.IsCompleted),
                _ => query
            };
        }

        public IEnumerable<TaskItem> SearchTasks(string query, TaskOwner owner, TaskFilterState filter)
        {
            var baseTasks = GetFilteredTasks(owner, filter);
            if (string.IsNullOrWhiteSpace(query))
                return baseTasks;
            string cleanQuery = query.Trim();
            return baseTasks.Where(t => t.Title.Contains(cleanQuery, System.StringComparison.OrdinalIgnoreCase));
        }

        public TaskStatistics GetStatistics()
        {
            var stats = new TaskStatistics
            {
                TotalTasks = Data.Tasks.Count,
                CompletedTasks = Data.Tasks.Count(t => t.IsCompleted),
                User1Total = Data.Tasks.Count(t => t.Owner == TaskOwner.User1),
                User1Completed = Data.Tasks.Count(t => t.Owner == TaskOwner.User1 && t.IsCompleted),
                User2Total = Data.Tasks.Count(t => t.Owner == TaskOwner.User2),
                User2Completed = Data.Tasks.Count(t => t.Owner == TaskOwner.User2 && t.IsCompleted),
                SharedTotal = Data.Tasks.Count(t => t.Owner == TaskOwner.Shared),
                SharedCompleted = Data.Tasks.Count(t => t.Owner == TaskOwner.Shared && t.IsCompleted)
            };
            return stats;
        }

        public string ExportTasksToReport()
        {
            var sb = new System.Text.StringBuilder();
            sb.AppendLine($"=== ЗВІТ З ДНЯ: {DateTime.Today:dd.MM.yyyy} ===");
            sb.AppendLine($"Користувачі: {Data.User1Name} та {Data.User2Name}");
            sb.AppendLine(new string('-', 40));
            var stats = GetStatistics();
            sb.AppendLine($"Загальний прогрес: {stats.CompletedTasks} з {stats.TotalTasks} ({stats.OverallPercent}%)");
            sb.AppendLine(new string('-', 40));
            sb.AppendLine($"\nЗавдання [{Data.User1Name}]:");
            foreach (var t in Data.Tasks.Where(x => x.Owner == TaskOwner.User1))
                sb.AppendLine($" [{(t.IsCompleted ? "X" : " ")}] {t.Title}");
            sb.AppendLine($"\nЗавдання [{Data.User2Name}]:");
            foreach (var t in Data.Tasks.Where(x => x.Owner == TaskOwner.User2))
                sb.AppendLine($" [{(t.IsCompleted ? "X" : " ")}] {t.Title}");
            sb.AppendLine("\nСпільні завдання:");
            foreach (var t in Data.Tasks.Where(x => x.Owner == TaskOwner.Shared))
                sb.AppendLine($" [{(t.IsCompleted ? "X" : " ")}] {t.Title}");
            return sb.ToString();
        }

        private void SeedInitialData()
        {
            Data.Tasks.Add(new TaskItem { Title = "Ранкова зарядка 15 хв", Owner = TaskOwner.User1 });
            Data.Tasks.Add(new TaskItem { Title = "Закрити задачі по спринту", Owner = TaskOwner.User1 });
            Data.Tasks.Add(new TaskItem { Title = "Прочитати 20 сторінок книги", Owner = TaskOwner.User2 });
            Data.Tasks.Add(new TaskItem { Title = "Практика англійської мови", Owner = TaskOwner.User2 });
            Data.Tasks.Add(new TaskItem { Title = "Прибрати на кухні", Owner = TaskOwner.Shared });
            Data.Tasks.Add(new TaskItem { Title = "Вечірня прогулянка", Owner = TaskOwner.Shared });
        }
    }
}
