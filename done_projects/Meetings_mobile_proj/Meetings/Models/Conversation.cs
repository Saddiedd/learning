using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Meetings.Models
{
    public class Conversation
    {
        public int OtherUserId { get; set; }
        public string OtherUserName { get; set; }
        public string OtherUserPhotoPath { get; set; }
        public string LastMessage { get; set; }
        public DateTime LastMessageTime { get; set; }
        public int UnreadCount { get; set; }
        public bool IsActive { get; set; } = true;
    }
}