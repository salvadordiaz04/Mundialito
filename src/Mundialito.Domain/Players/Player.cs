using Mundialito.Domain.Common;

namespace Mundialito.Domain.Players;

public enum PlayerPosition
{
    Goalkeeper = 0,
    Defender = 1,
    Midfielder = 2,
    Forward = 3
}

public sealed class Player : Entity
{
    public const int NameMaxLength = 80;

    private Player(Guid id, Guid teamId, string firstName, string lastName, int shirtNumber, PlayerPosition position)
        : base(id)
    {
        TeamId = teamId;
        FirstName = firstName;
        LastName = lastName;
        ShirtNumber = shirtNumber;
        Position = position;
    }

    private Player() { }

    public Guid TeamId { get; private set; }
    public string FirstName { get; private set; } = string.Empty;
    public string LastName { get; private set; } = string.Empty;
    public int ShirtNumber { get; private set; }
    public PlayerPosition Position { get; private set; }

    public static Result<Player> Create(Guid teamId, string firstName, string lastName, int shirtNumber, PlayerPosition position)
    {
        var validation = Validate(firstName, lastName, shirtNumber, position);
        if (validation.IsFailure)
            return validation.Error;

        return new Player(Guid.NewGuid(), teamId, firstName.Trim(), lastName.Trim(), shirtNumber, position);
    }

    public Result Update(string firstName, string lastName, int shirtNumber, PlayerPosition position)
    {
        var validation = Validate(firstName, lastName, shirtNumber, position);
        if (validation.IsFailure)
            return validation;

        FirstName = firstName.Trim();
        LastName = lastName.Trim();
        ShirtNumber = shirtNumber;
        Position = position;
        return Result.Success();
    }

    private static Result Validate(string firstName, string lastName, int shirtNumber, PlayerPosition position)
    {
        if (string.IsNullOrWhiteSpace(firstName) || string.IsNullOrWhiteSpace(lastName))
            return Result.Failure(PlayerErrors.NameRequired);
        if (firstName.Trim().Length > NameMaxLength || lastName.Trim().Length > NameMaxLength)
            return Result.Failure(PlayerErrors.NameTooLong);
        if (shirtNumber is < 1 or > 99)
            return Result.Failure(PlayerErrors.InvalidShirtNumber);
        if (!Enum.IsDefined(position))
            return Result.Failure(PlayerErrors.InvalidPosition);
        return Result.Success();
    }
}
