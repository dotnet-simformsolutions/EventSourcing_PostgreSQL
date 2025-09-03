using EventSourcingApiDemo.Domain;
using EventSourcingApiDemo.Models;
using EventSourcingApiDemo.Repository;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace EventSourcingApiDemo.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AccountsController : ControllerBase
    {
        private readonly EventRepository _repo;
        private const string StreamType = "Account";

        public AccountsController(EventRepository repo)
        {
            _repo = repo;
        }

        [HttpPost]
        public async Task<IActionResult> Open(OpenAccountRequest req)
        {
            var id = Guid.NewGuid();
            var agg = AccountAggregate.Create(id, req.OwnerName, req.InitialBalance);
            await _repo.SaveAsync(StreamType, id, 0, agg.DequeueUncommittedEvents());
            return Ok(new { accountId = id });
        }

        [HttpPost("{id:guid}/deposit")]
        public async Task<IActionResult> Deposit(Guid id, DepositRequest req)
        {
            var past = await _repo.LoadAsync(StreamType, id);
            if (past.Count == 0) return NotFound();

            var agg = new AccountAggregate();
            agg.Rehydrate(past);
            agg.Deposit(req.Amount);

            await _repo.SaveAsync(StreamType, id, past.Count, agg.DequeueUncommittedEvents());
            return Ok();
        }

        [HttpPost("{id:guid}/withdraw")]
        public async Task<IActionResult> Withdraw(Guid id, WithdrawRequest req)
        {
            var past = await _repo.LoadAsync(StreamType, id);
            if (past.Count == 0) return NotFound();

            var agg = new AccountAggregate();
            agg.Rehydrate(past);
            try
            {
                agg.Withdraw(req.Amount);
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }

            await _repo.SaveAsync(StreamType, id, past.Count, agg.DequeueUncommittedEvents());
            return Ok();
        }

        [HttpGet("{id:guid}")]
        public async Task<IActionResult> Get(Guid id)
        {
            var past = await _repo.LoadAsync(StreamType, id);
            if (past.Count == 0) return NotFound();

            var agg = new AccountAggregate();
            agg.Rehydrate(past);

            return Ok(new { agg.Id, agg.OwnerName, agg.Balance, agg.Version });
        }
    }
}
