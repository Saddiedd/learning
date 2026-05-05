using SQLite;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Meetings.Models
{
    [Table("ProfileChangeRequests")]
    public class ProfileChangeRequest
    {
        [PrimaryKey, AutoIncrement]
        public int ID { get; set; }

        [NotNull]
        public int UserID { get; set; } // FK к Users

        [NotNull]
        public string FieldName { get; set; } // Какое поле изменяется: "Name", "Age", "Gender"

        [NotNull]
        public string OldValue { get; set; }

        [NotNull]
        public string NewValue { get; set; }

        // Статус: "Pending", "Approved", "Rejected"
        public string Status { get; set; } = "Pending";

        public DateTime RequestedAt { get; set; } = DateTime.Now;
        public DateTime? ResolvedAt { get; set; }

        // ID модератора, который разрешил/отклонил
        public int? ModeratorID { get; set; }
    }
}
