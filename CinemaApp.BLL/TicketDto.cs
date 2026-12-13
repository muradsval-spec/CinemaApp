using System;
using System.Collections.Generic;
using System.Text;

namespace CinemaApp.BLL
{
    public class TicketDto
    {
        public int Id { get; set; }
        public int SessionId { get; set; }
        public string MovieTitle { get; set; } = string.Empty;
        public int Hall { get; set; }
        public DateTime SessionStartTime { get; set; }
        public int Row { get; set; }
        public int Seat { get; set; }
        public string CustomerName { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public DateTime SoldAt { get; set; }
    }
}
