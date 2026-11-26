using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using HepsiburadaOrderService.Models.HepsiburadaContext;

namespace HepsiburadaOrderService.Services
{
    public interface IHepsiburadaOrderClient
    {
        Task<IReadOnlyList<HepsiburadaOrderContext>> GetOrdersAsync(CancellationToken cancellationToken = default);
    }
}
