using abibas_back.Models;
using Microsoft.AspNetCore.Mvc;

namespace abibas_back.Controllers
{
    [ApiController]
    [Route("checkout")]
    public class CheckoutController : ControllerBase
    {
        private readonly AppDbContext _context;

        public CheckoutController(AppDbContext context)
        {
            _context = context;
        }


    }
}
