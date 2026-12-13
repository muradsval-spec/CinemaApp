using System;
using System.Collections.Generic;
using System.Text;

namespace CinemaApp.BLL
{
    public class SessionDto
    {
        public int Id { get; set; }
        public int MovieId { get; set; }
        public string MovieTitle { get; set; } = string.Empty;
        public int Hall { get; set; }
        public DateTime StartTime { get; set; }
        public DateTime EndTime { get; set; }
        public decimal Price { get; set; }
        public int SoldCount { get; set; }
    }
}
