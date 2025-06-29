using System;

namespace BarbarosKs.Shared.DTOs.DTOs
{
    public class CrewMemberDto
    {
        public Guid Id { get; set; }
        public string Name { get; set; }
        public string Role { get; set; }
        public int Level { get; set; }
        public int Skill { get; set; }
        public int Salary { get; set; }
        public DateTime HiredAt { get; set; }
    }
}