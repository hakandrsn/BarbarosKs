using System;
using BarbarosKs.Shared.Enums;

namespace BarbarosKs.Shared.DTOs
{
    public class CreateShipDto
    {
        public string ShipName { get; set; }
        public ShipType ShipType { get; set; }
    }
}