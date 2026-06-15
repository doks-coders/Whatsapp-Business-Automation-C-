namespace WhatsappRAG.Shared.Dtos
{
    public record CreateUserRequest(string Name, string PhoneNumber, string? SecurityQuestion, string? SecurityAnswer);

    public record UserAccountDto(int Id, string Name, string PhoneNumber, string AccountNumber, decimal Balance, DateTime CreatedAt);

    public record ContactDto(int Id, string Name, string AccountNumber, string PhoneNumber);

    public record CreditRequest(string AccountNumber, decimal Amount, string? Description);

    public record TransferRequest(string FromAccountNumber, string ToAccountNumber, decimal Amount, string? Description);

    public record WalletBalanceDto(string AccountNumber, string Name, decimal Balance);

    public record LedgerEntryDto(
        int Id,
        string Type,
        decimal Amount,
        decimal BalanceAfter,
        string? Description,
        string? CounterpartyAccountNumber,
        DateTime CreatedAt);

    public record WalletOperationResultDto(bool Success, string? Error, decimal? Balance);

    public record TransferResultDto(bool Success, string? Error, decimal? FromBalance, decimal? ToBalance);
}
