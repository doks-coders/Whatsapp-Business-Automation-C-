using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using WhatsappRAG.Domain.Entities;
using WhatsappRAG.Domain.Enums;
using WhatsappRAG.Infrastructure.Data;
using WhatsappRAG.Shared.Dtos;

namespace WhatsappRAG.Infrastructure.Services
{
    public class WalletService
    {
        private readonly AppDbContext _db;

        public WalletService(AppDbContext db)
        {
            _db = db;
        }

        public async Task<UserAccountDto> CreateUserAsync(
            string name, string phoneNumber, string? securityQuestion, string? securityAnswer, CancellationToken cancellationToken = default)
        {
            var accountNumber = await GenerateUniqueAccountNumberAsync(cancellationToken);

            var user = new UserAccount
            {
                Name = name,
                PhoneNumber = phoneNumber,
                AccountNumber = accountNumber,
                SecurityQuestion = string.IsNullOrWhiteSpace(securityQuestion) ? null : securityQuestion,
                SecurityAnswerHash = string.IsNullOrWhiteSpace(securityAnswer) ? null : Hash(securityAnswer),
                Balance = 0,
                CreatedAt = DateTime.UtcNow
            };

            _db.UserAccounts.Add(user);
            await _db.SaveChangesAsync(cancellationToken);

            return ToDto(user);
        }

        public async Task<IReadOnlyList<UserAccountDto>> GetUsersAsync(CancellationToken cancellationToken = default)
        {
            return await _db.UserAccounts
                .OrderBy(u => u.Name)
                .Select(u => new UserAccountDto(u.Id, u.Name, u.PhoneNumber, u.AccountNumber, u.Balance, u.CreatedAt))
                .ToListAsync(cancellationToken);
        }

        public async Task<IReadOnlyList<ContactDto>> SearchContactsAsync(string query, CancellationToken cancellationToken = default)
        {
            query = query.Trim();

            return await _db.UserAccounts
                .Where(u => u.Name.Contains(query) || u.AccountNumber.Contains(query))
                .OrderBy(u => u.Name)
                .Take(20)
                .Select(u => new ContactDto(u.Id, u.Name, u.AccountNumber, u.PhoneNumber))
                .ToListAsync(cancellationToken);
        }

        public async Task<UserAccountDto?> GetUserByPhoneNumberAsync(string phoneNumber, CancellationToken cancellationToken = default)
        {
            var user = await _db.UserAccounts.FirstOrDefaultAsync(u => u.PhoneNumber == phoneNumber, cancellationToken);
            return user is null ? null : ToDto(user);
        }

        public async Task<ContactDto?> GetContactByAccountNumberAsync(string accountNumber, CancellationToken cancellationToken = default)
        {
            var user = await _db.UserAccounts.FirstOrDefaultAsync(u => u.AccountNumber == accountNumber, cancellationToken);
            return user is null ? null : new ContactDto(user.Id, user.Name, user.AccountNumber, user.PhoneNumber);
        }

        public async Task<WalletBalanceDto?> GetBalanceAsync(string accountNumber, CancellationToken cancellationToken = default)
        {
            var user = await _db.UserAccounts.FirstOrDefaultAsync(u => u.AccountNumber == accountNumber, cancellationToken);
            return user is null ? null : new WalletBalanceDto(user.AccountNumber, user.Name, user.Balance);
        }

        public async Task<IReadOnlyList<LedgerEntryDto>?> GetTransactionHistoryAsync(string accountNumber, CancellationToken cancellationToken = default)
        {
            var user = await _db.UserAccounts.FirstOrDefaultAsync(u => u.AccountNumber == accountNumber, cancellationToken);
            if (user is null)
            {
                return null;
            }

            return await _db.LedgerEntries
                .Where(l => l.UserAccountId == user.Id)
                .OrderByDescending(l => l.CreatedAt)
                .Select(l => new LedgerEntryDto(
                    l.Id,
                    l.Type.ToString(),
                    l.Amount,
                    l.BalanceAfter,
                    l.Description,
                    l.CounterpartyAccountNumber,
                    l.CreatedAt))
                .ToListAsync(cancellationToken);
        }

        public async Task<WalletOperationResultDto> CreditAsync(
            string accountNumber, decimal amount, string? description, CancellationToken cancellationToken = default)
        {
            if (amount <= 0)
            {
                return new WalletOperationResultDto(false, "Amount must be greater than zero.", null);
            }

            var user = await _db.UserAccounts.FirstOrDefaultAsync(u => u.AccountNumber == accountNumber, cancellationToken);
            if (user is null)
            {
                return new WalletOperationResultDto(false, "Account not found.", null);
            }

            user.Balance += amount;

            _db.LedgerEntries.Add(new LedgerEntry
            {
                UserAccountId = user.Id,
                Type = LedgerEntryType.Credit,
                Amount = amount,
                BalanceAfter = user.Balance,
                Description = string.IsNullOrWhiteSpace(description) ? "Wallet funding" : description,
                TransactionReference = Guid.NewGuid(),
                CreatedAt = DateTime.UtcNow
            });

            await _db.SaveChangesAsync(cancellationToken);

            return new WalletOperationResultDto(true, null, user.Balance);
        }

        public async Task<TransferResultDto> TransferAsync(
            string fromAccountNumber, string toAccountNumber, decimal amount, string? description, CancellationToken cancellationToken = default)
        {
            if (amount <= 0)
            {
                return new TransferResultDto(false, "Amount must be greater than zero.", null, null);
            }

            if (string.Equals(fromAccountNumber, toAccountNumber, StringComparison.OrdinalIgnoreCase))
            {
                return new TransferResultDto(false, "Cannot transfer to the same account.", null, null);
            }

            var from = await _db.UserAccounts.FirstOrDefaultAsync(u => u.AccountNumber == fromAccountNumber, cancellationToken);
            if (from is null)
            {
                return new TransferResultDto(false, "Sender account not found.", null, null);
            }

            var to = await _db.UserAccounts.FirstOrDefaultAsync(u => u.AccountNumber == toAccountNumber, cancellationToken);
            if (to is null)
            {
                return new TransferResultDto(false, "Recipient account not found.", null, null);
            }

            if (from.Balance < amount)
            {
                return new TransferResultDto(false, "Insufficient funds.", from.Balance, to.Balance);
            }

            var reference = Guid.NewGuid();
            var now = DateTime.UtcNow;

            from.Balance -= amount;
            to.Balance += amount;

            _db.LedgerEntries.Add(new LedgerEntry
            {
                UserAccountId = from.Id,
                Type = LedgerEntryType.Debit,
                Amount = amount,
                BalanceAfter = from.Balance,
                Description = string.IsNullOrWhiteSpace(description) ? $"Transfer to {to.Name}" : description,
                CounterpartyAccountNumber = to.AccountNumber,
                TransactionReference = reference,
                CreatedAt = now
            });

            _db.LedgerEntries.Add(new LedgerEntry
            {
                UserAccountId = to.Id,
                Type = LedgerEntryType.Credit,
                Amount = amount,
                BalanceAfter = to.Balance,
                Description = string.IsNullOrWhiteSpace(description) ? $"Transfer from {from.Name}" : description,
                CounterpartyAccountNumber = from.AccountNumber,
                TransactionReference = reference,
                CreatedAt = now
            });

            await _db.SaveChangesAsync(cancellationToken);

            return new TransferResultDto(true, null, from.Balance, to.Balance);
        }

        private async Task<string> GenerateUniqueAccountNumberAsync(CancellationToken cancellationToken)
        {
            for (var attempt = 0; attempt < 10; attempt++)
            {
                var candidate = Random.Shared.NextInt64(1000000000, 9999999999).ToString();
                if (!await _db.UserAccounts.AnyAsync(u => u.AccountNumber == candidate, cancellationToken))
                {
                    return candidate;
                }
            }

            throw new InvalidOperationException("Could not generate a unique account number.");
        }

        private static string Hash(string value)
        {
            var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(value.Trim().ToLowerInvariant()));
            return Convert.ToHexString(bytes);
        }

        private static UserAccountDto ToDto(UserAccount user) =>
            new(user.Id, user.Name, user.PhoneNumber, user.AccountNumber, user.Balance, user.CreatedAt);
    }
}
