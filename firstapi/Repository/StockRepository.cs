using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using firstapi.Data;
using firstapi.Interfaces;
using firstapi.Models;

namespace firstapi.Repository
{
    public class StockRepository : IStockRepository
    {
        private readonly ApplicationDBContext _context;
        public StockRepository(ApplicationDBContext context)
        {
            _context = context;
        }
        public Task<List<Stock>> GetAllStocksAsync()
        {
            return _context.Stocks.ToListAsync();
        }
    }
}