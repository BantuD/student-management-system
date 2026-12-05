namespace Coaching.Domain.Users;

/// <summary>Coaching ke andar ke roles. (Agency ke Super Admin alag table me honge - platform_users.)</summary>
public enum UserRole
{
    Owner,
    Staff,
    Teacher,
    Student
}
