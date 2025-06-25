namespace BarbarosKs.core.DTOs;

// DTO: Asla şifre gibi hassas verileri dışarı sızdırmayız.
public class PlayerDto
{
    public Guid Id { get; set; }
    public string Username { get; set; }
    public int Level { get; set; }
    public int Experience { get; set; }
}