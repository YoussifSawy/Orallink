public class UserUpdateDto
{
    public string Name { get; set; }
    public string Email { get; set; }
    public string Role { get; set; }
    public string? Password { get; set; } // optional: only update if provided
}