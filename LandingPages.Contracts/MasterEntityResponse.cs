namespace LandingPages.Contracts
{
    public sealed record MasterEntityResponse<TKey>(
        TKey Id, string Name, string Description) where TKey : IEquatable<TKey>;
}
