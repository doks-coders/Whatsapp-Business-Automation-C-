using Microsoft.AspNetCore.Mvc;
using WhatsappRAG.Infrastructure.Services;
using WhatsappRAG.Shared.Dtos;

namespace WhatsappRAG.API.Controllers
{
    [ApiController]
    [Route("wallet")]
    public class WalletController : ControllerBase
    {
        private readonly WalletService _walletService;

        public WalletController(WalletService walletService)
        {
            _walletService = walletService;
        }

        [HttpPost("users")]
        public async Task<ActionResult<UserAccountDto>> CreateUser(CreateUserRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Name) || string.IsNullOrWhiteSpace(request.PhoneNumber))
            {
                return BadRequest("Name and PhoneNumber are required.");
            }

            var user = await _walletService.CreateUserAsync(
                request.Name, request.PhoneNumber, request.SecurityQuestion, request.SecurityAnswer);

            return Ok(user);
        }

        [HttpGet("users")]
        public async Task<ActionResult<IReadOnlyList<UserAccountDto>>> GetUsers()
        {
            return Ok(await _walletService.GetUsersAsync());
        }

        [HttpGet("contacts/search")]
        public async Task<ActionResult<IReadOnlyList<ContactDto>>> SearchContacts([FromQuery] string query)
        {
            if (string.IsNullOrWhiteSpace(query))
            {
                return Ok(Array.Empty<ContactDto>());
            }

            return Ok(await _walletService.SearchContactsAsync(query));
        }

        [HttpPost("credit")]
        public async Task<ActionResult<WalletOperationResultDto>> Credit(CreditRequest request)
        {
            var result = await _walletService.CreditAsync(request.AccountNumber, request.Amount, request.Description);
            return result.Success ? Ok(result) : BadRequest(result);
        }

        [HttpPost("transfer")]
        public async Task<ActionResult<TransferResultDto>> Transfer(TransferRequest request)
        {
            var result = await _walletService.TransferAsync(
                request.FromAccountNumber, request.ToAccountNumber, request.Amount, request.Description);

            return result.Success ? Ok(result) : BadRequest(result);
        }

        [HttpGet("{accountNumber}/balance")]
        public async Task<ActionResult<WalletBalanceDto>> GetBalance(string accountNumber)
        {
            var balance = await _walletService.GetBalanceAsync(accountNumber);
            return balance is null ? NotFound() : Ok(balance);
        }

        [HttpGet("{accountNumber}/transactions")]
        public async Task<ActionResult<IReadOnlyList<LedgerEntryDto>>> GetTransactions(string accountNumber)
        {
            var history = await _walletService.GetTransactionHistoryAsync(accountNumber);
            return history is null ? NotFound() : Ok(history);
        }
    }
}
