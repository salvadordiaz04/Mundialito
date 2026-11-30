using Mundialito.Domain.Common;

namespace Mundialito.Domain.Teams;

public sealed class Team : Entity
{
    public const int NameMaxLength = 100;
    public const int CityMaxLength = 100;

    private Team(Guid id, string name, string? city, DateTime createdAtUtc) : base(id)
    {
        Name = name;
        City = city;
        CreatedAtUtc = createdAtUtc;
    }

    private Team() { }

    public string Name { get; private set; } = string.Empty;
    public string? City { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }

    public static Result<Team> Create(string name, string? city, DateTime nowUtc)
    {
        var validation = Validate(name, city);
        if (validation.IsFailure)
            return validation.Error;

        var team = new Team(Guid.NewGuid(), name.Trim(), Normalize(city), nowUtc);
        team.Raise(new TeamCreatedDomainEvent(team.Id, team.Name));
        return team;
    }

    /// <summary>Full replacement (PUT semantics).</summary>
    public Result Update(string name, string? city)
    {
        var validation = Validate(name, city);
        if (validation.IsFailure)
            return validation;

        Name = name.Trim();
        City = Normalize(city);
        return Result.Success();
    }

    private static Result Validate(string name, string? city)
    {
        if (string.IsNullOrWhiteSpace(name))
            return Result.Failure(TeamErrors.NameRequired);
        if (name.Trim().Length > NameMaxLength)
            return Result.Failure(TeamErrors.NameTooLong);
        if (city is not null && city.Trim().Length > CityMaxLength)
            return Result.Failure(TeamErrors.CityTooLong);
        return Result.Success();
    }

    private static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
