using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using clinic_management_web.Models;

namespace clinic_management_web.Data
{
    public static class StaffTaskRepository
    {
        private static readonly string[] TaskStatuses =
        {
            "Pending",
            "InProgress",
            "Completed"
        };
        public static IEnumerable<string> GetTaskStatuses()
        {
            return TaskStatuses;
        }

        public static IList<StaffTask> GetAll()
        {
            const string sql = @"
SELECT t.taskID, t.assignedToStaffID, t.assignedByStaffID, t.taskTitle, t.taskDescription, t.taskStatus, t.dueDate,
       assignedTo.firstName AS assignedToFirstName, assignedTo.lastName AS assignedToLastName,
       assignedBy.firstName AS assignedByFirstName, assignedBy.lastName AS assignedByLastName
FROM dbo.StaffTask t
JOIN dbo.vw_StaffDirectory assignedTo ON assignedTo.staffID = t.assignedToStaffID
JOIN dbo.vw_StaffDirectory assignedBy ON assignedBy.staffID = t.assignedByStaffID
WHERE t.isDeleted = 0
ORDER BY t.dueDate, t.taskID DESC";
            return ReadTasks(sql, null);
        }

        public static IList<StaffTask> GetForStaff(int staffId)
        {
            const string sql = @"
SELECT t.taskID, t.assignedToStaffID, t.assignedByStaffID, t.taskTitle, t.taskDescription, t.taskStatus, t.dueDate,
       assignedTo.firstName AS assignedToFirstName, assignedTo.lastName AS assignedToLastName,
       assignedBy.firstName AS assignedByFirstName, assignedBy.lastName AS assignedByLastName
FROM dbo.StaffTask t
JOIN dbo.vw_StaffDirectory assignedTo ON assignedTo.staffID = t.assignedToStaffID
JOIN dbo.vw_StaffDirectory assignedBy ON assignedBy.staffID = t.assignedByStaffID
WHERE t.isDeleted = 0 AND t.assignedToStaffID = @StaffId
ORDER BY t.dueDate, t.taskID DESC";
            return ReadTasks(sql, staffId);
        }

        private static IList<StaffTask> ReadTasks(string sql, int? staffId)
        {
            var tasks = new List<StaffTask>();
            using (var connection = new SqlConnection(DatabaseHelper.ConnectionString))
            using (var command = new SqlCommand(sql, connection))
            {
                if (staffId.HasValue)
                {
                    command.Parameters.AddWithValue("@StaffId", staffId.Value);
                }

                connection.Open();
                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        tasks.Add(new StaffTask { TaskId = (int)reader["taskID"], AssignedToStaffId = (int)reader["assignedToStaffID"], AssignedToName = ((string)reader["assignedToFirstName"] + " " + (string)reader["assignedToLastName"]).Trim(), AssignedByStaffId = (int)reader["assignedByStaffID"], AssignedByName = ((string)reader["assignedByFirstName"] + " " + (string)reader["assignedByLastName"]).Trim(), TaskTitle = (string)reader["taskTitle"], TaskDescription = reader["taskDescription"] as string, TaskStatus = (string)reader["taskStatus"], DueDate = reader["dueDate"] as DateTime? });
                    }
                }
            }

            return tasks;
        }

        public static void Create(int assignedToStaffId, int assignedByStaffId, string taskTitle, string taskDescription, DateTime? dueDate)
        {
            throw new UnauthorizedAccessException("This operation is only available in the clinic desktop application.");
        }

        public static void UpdateStatus(int taskId, int assignedToStaffId, string status)
        {
            throw new UnauthorizedAccessException("This operation is only available in the clinic desktop application.");
        }
    }
}
