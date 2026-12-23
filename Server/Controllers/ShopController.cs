using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using System.Collections.Generic;
using Microsoft.AspNetCore.Http;
using Oqtane.Shared;
using Oqtane.Enums;
using Oqtane.Infrastructure;
using GIBS.Module.Shop.Services;
using Oqtane.Controllers;
using System.Net;
using System.Threading.Tasks;

namespace GIBS.Module.Shop.Controllers
{
    [Route(ControllerRoutes.ApiRoute)]
    public class ShopController : ModuleControllerBase
    {
        private readonly IShopService _ShopService;

        public ShopController(IShopService ShopService, ILogManager logger, IHttpContextAccessor accessor) : base(logger, accessor)
        {
            _ShopService = ShopService;
        }

        // GET: api/<controller>?moduleid=x
        [HttpGet]
        [Authorize(Policy = PolicyNames.ViewModule)]
        public async Task<IEnumerable<Models.Shop>> Get(string moduleid)
        {
            int ModuleId;
            if (int.TryParse(moduleid, out ModuleId) && IsAuthorizedEntityId(EntityNames.Module, ModuleId))
            {
                return await _ShopService.GetShopsAsync(ModuleId);
            }
            else
            {
                _logger.Log(LogLevel.Error, this, LogFunction.Security, "Unauthorized Shop Get Attempt {ModuleId}", moduleid);
                HttpContext.Response.StatusCode = (int)HttpStatusCode.Forbidden;
                return null;
            }
        }

        // GET api/<controller>/5
        [HttpGet("{id}/{moduleid}")]
        [Authorize(Policy = PolicyNames.ViewModule)]
        public async Task<Models.Shop> Get(int id, int moduleid)
        {
            Models.Shop Shop = await _ShopService.GetShopAsync(id, moduleid);
            if (Shop != null && IsAuthorizedEntityId(EntityNames.Module, Shop.ModuleId))
            {
                return Shop;
            }
            else
            { 
                _logger.Log(LogLevel.Error, this, LogFunction.Security, "Unauthorized Shop Get Attempt {ShopId} {ModuleId}", id, moduleid);
                HttpContext.Response.StatusCode = (int)HttpStatusCode.Forbidden;
                return null;
            }
        }

        // POST api/<controller>
        [HttpPost]
        [Authorize(Policy = PolicyNames.EditModule)]
        public async Task<Models.Shop> Post([FromBody] Models.Shop Shop)
        {
            if (ModelState.IsValid && IsAuthorizedEntityId(EntityNames.Module, Shop.ModuleId))
            {
                Shop = await _ShopService.AddShopAsync(Shop);
            }
            else
            {
                _logger.Log(LogLevel.Error, this, LogFunction.Security, "Unauthorized Shop Post Attempt {Shop}", Shop);
                HttpContext.Response.StatusCode = (int)HttpStatusCode.Forbidden;
                Shop = null;
            }
            return Shop;
        }

        // PUT api/<controller>/5
        [HttpPut("{id}")]
        [Authorize(Policy = PolicyNames.EditModule)]
        public async Task<Models.Shop> Put(int id, [FromBody] Models.Shop Shop)
        {
            if (ModelState.IsValid && Shop.ShopId == id && IsAuthorizedEntityId(EntityNames.Module, Shop.ModuleId))
            {
                Shop = await _ShopService.UpdateShopAsync(Shop);
            }
            else
            {
                _logger.Log(LogLevel.Error, this, LogFunction.Security, "Unauthorized Shop Put Attempt {Shop}", Shop);
                HttpContext.Response.StatusCode = (int)HttpStatusCode.Forbidden;
                Shop = null;
            }
            return Shop;
        }

        // DELETE api/<controller>/5
        [HttpDelete("{id}/{moduleid}")]
        [Authorize(Policy = PolicyNames.EditModule)]
        public async Task Delete(int id, int moduleid)
        {
            Models.Shop Shop = await _ShopService.GetShopAsync(id, moduleid);
            if (Shop != null && IsAuthorizedEntityId(EntityNames.Module, Shop.ModuleId))
            {
                await _ShopService.DeleteShopAsync(id, Shop.ModuleId);
            }
            else
            {
                _logger.Log(LogLevel.Error, this, LogFunction.Security, "Unauthorized Shop Delete Attempt {ShopId} {ModuleId}", id, moduleid);
                HttpContext.Response.StatusCode = (int)HttpStatusCode.Forbidden;
            }
        }
    }
}
