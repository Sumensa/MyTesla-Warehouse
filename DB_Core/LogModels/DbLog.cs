using DB_Core.Attributes;
using System;

namespace DB_Core.LogModels
{
    [Table("DbLogs")]
    public class DbLog
    {
        [Key]
        public int Id { get; set; }
        [Column]
        public string Level { get; set; }
        [Column]
        public string Message { get; set; }
        [Column]
        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
} 