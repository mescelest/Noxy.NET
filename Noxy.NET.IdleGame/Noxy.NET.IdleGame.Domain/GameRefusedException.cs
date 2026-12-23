using Noxy.NET.IdleGame.Contract;

namespace Noxy.NET.IdleGame.Domain;

public class GameRefusedException(GameRefusalEnum refusal) : Exception($"The action was refused: {refusal}.")
{
    public GameRefusalEnum Refusal => refusal;
}
