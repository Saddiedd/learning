using SQLite;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Meetings.Models
{
    [Table("Messages")]
    public class Message
    {
        [PrimaryKey, AutoIncrement]
        public int ID { get; set; }

        [NotNull]
        public int FromUserID { get; set; } // Отправитель

        [NotNull]
        public int ToUserID { get; set; } // Получатель

        [NotNull]
        public string MessageText { get; set; } // Текст сообщения

        public DateTime SentAt { get; set; } = DateTime.Now;
        public bool IsRead { get; set; } = false;
        
        [Ignore]
        public bool IsMyMessage { get; set; }
    }
}
