using System;
using DualTaskTracker.Models;

namespace DualTaskTracker.Services
{
    public static class DataIntegrityTests
    {
        public static bool RunAllTests(DataManager dataManager)
        {
            bool t1 = TestAddTaskValidation(dataManager);
            bool t2 = TestPriorityAssignment(dataManager);
            bool t3 = TestStatisticsCalculation(dataManager);
            bool t4 = TestSpecialCharactersAndLength(dataManager);
            bool t5 = TestCompleteAllTasks(dataManager);
            return t1 && t2 && t3 && t4 && t5;
        }

        private static bool TestAddTaskValidation(DataManager dm)
        {
            int before = dm.Data.Tasks.Count;
            dm.AddTask("   ", TaskOwner.User1);
            return dm.Data.Tasks.Count == before;
        }

        private static bool TestPriorityAssignment(DataManager dm)
        {
            string testTitle = $"Test_Priority_{Guid.NewGuid():N}";
            dm.AddTask(testTitle, TaskOwner.User1, TaskPriority.High);
            var task = dm.Data.Tasks.Find(t => t.Title == testTitle);
            bool passed = task != null && task.Priority == TaskPriority.High;
            if (task != null) dm.RemoveTask(task.Id);
            return passed;
        }

        private static bool TestStatisticsCalculation(DataManager dm)
        {
            var stats = dm.GetStatistics();
            return stats.TotalTasks >= 0 && stats.OverallPercent >= 0 && stats.OverallPercent <= 100;
        }

        public static bool TestSpecialCharactersAndLength(DataManager dm)
        {
            string specialTitle = "Test <script>alert('xss')</script> & \"quotes\" — 100% 👍";
            dm.AddTask(specialTitle, TaskOwner.Shared, TaskPriority.High);
            var task = dm.Data.Tasks.Find(t => t.Title == specialTitle);
            bool found = task != null && task.Owner == TaskOwner.Shared;
            if (task != null) dm.RemoveTask(task.Id);
            return found;
        }

        public static bool TestCompleteAllTasks(DataManager dm)
        {
            string title = $"Test_CompleteAll_{Guid.NewGuid():N}";
            dm.AddTask(title, TaskOwner.User1);
            dm.CompleteAllTasks();
            var task = dm.Data.Tasks.Find(t => t.Title == title);
            bool passed = task != null && task.IsCompleted;
            if (task != null) dm.RemoveTask(task.Id);
            return passed;
        }
    }
}
