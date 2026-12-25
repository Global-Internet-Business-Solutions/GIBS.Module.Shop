using System;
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
    public class ProductController : ModuleControllerBase
    {
        private readonly IProductService _productService;

        public ProductController(IProductService productService, ILogManager logger, IHttpContextAccessor accessor) : base(logger, accessor)
        {
            _productService = productService;
        }

        [HttpGet("catalog/{moduleId}")]
        [Authorize(Policy = PolicyNames.ViewModule)]
        public async Task<ActionResult<List<Models.CatalogProduct>>> GetCatalog(int moduleId)
        {
            if (!IsAuthorizedEntityId(EntityNames.Module, moduleId))
            {
                _logger.Log(LogLevel.Error, this, LogFunction.Security, "Unauthorized Catalog Access Attempt {ModuleId}", moduleId);
                return Forbid();
            }
            try
            {
                return Ok(await _productService.GetCatalogAsync(moduleId));
            }
            catch (UnauthorizedAccessException)
            {
                return Forbid();
            }
            catch (InvalidOperationException ex)
            {
                _logger.Log(LogLevel.Error, this, LogFunction.Read, ex, "Invalid Catalog Configuration {ModuleId}", moduleId);
                return Conflict(new { error = "The Shop catalog is not configured." });
            }
        }

        [HttpPut("catalog/{moduleId}/{backOfficeModuleId}")]
        [Authorize(Policy = PolicyNames.EditModule)]
        public async Task<ActionResult<bool>> ApproveCatalog(int moduleId, int backOfficeModuleId)
        {
            if (!IsAuthorizedEntityId(EntityNames.Module, moduleId))
            {
                _logger.Log(LogLevel.Error, this, LogFunction.Security, "Unauthorized Catalog Approval Attempt {ModuleId}", moduleId);
                return Forbid();
            }
            try
            {
                await _productService.ApproveCatalogAsync(moduleId, backOfficeModuleId);
                return Ok(true);
            }
            catch (UnauthorizedAccessException)
            {
                return Forbid();
            }
        }

        // GET: api/<controller>?moduleid=x
        [HttpGet]
        [Authorize(Policy = PolicyNames.ViewModule)]
        public async Task<IEnumerable<Models.Product>> Get(string moduleid)
        {
            int ModuleId;
            if (int.TryParse(moduleid, out ModuleId) && IsAuthorizedEntityId(EntityNames.Module, ModuleId))
            {
                return await _productService.GetProductsAsync(ModuleId);
            }
            else
            {
                _logger.Log(LogLevel.Error, this, LogFunction.Security, "Unauthorized Product Get Attempt {ModuleId}", moduleid);
                HttpContext.Response.StatusCode = (int)HttpStatusCode.Forbidden;
                return null;
            }
        }

        // GET api/<controller>/5
        [HttpGet("{id}/{moduleid}")]
        [Authorize(Policy = PolicyNames.ViewModule)]
        public async Task<Models.Product> Get(int id, int moduleid)
        {
            Models.Product Product = await _productService.GetProductAsync(id, moduleid);
            if (Product != null && IsAuthorizedEntityId(EntityNames.Module, Product.ModuleId))
            {
                return Product;
            }
            else
            { 
                _logger.Log(LogLevel.Error, this, LogFunction.Security, "Unauthorized Product Get Attempt {ProductId} {ModuleId}", id, moduleid);
                HttpContext.Response.StatusCode = (int)HttpStatusCode.Forbidden;
                return null;
            }
        }

        // POST api/<controller>
        [HttpPost]
        [Authorize(Policy = PolicyNames.EditModule)]
        public async Task<ActionResult<Models.Product>> Post([FromBody] Models.Product Product)
        {
            if (Product == null || !ModelState.IsValid)
            {
                _logger.Log(LogLevel.Error, this, LogFunction.Create, "Invalid Product Create Request");
                return BadRequest(new { error = "Invalid product data." });
            }
            if (!IsAuthorizedEntityId(EntityNames.Module, Product.ModuleId))
            {
                _logger.Log(LogLevel.Error, this, LogFunction.Security, "Unauthorized Product Create Attempt {ModuleId}", Product.ModuleId);
                return Forbid();
            }
            try
            {
                var product = await _productService.AddProductAsync(Product);
                return product == null ? Forbid() : Ok(product);
            }
            catch (ArgumentException)
            {
                _logger.Log(LogLevel.Error, this, LogFunction.Create, "Invalid Product Create Request {ModuleId}", Product.ModuleId);
                return BadRequest(new { error = "Invalid product data." });
            }
        }

        // PUT api/<controller>/5
        [HttpPut("{id}")]
        [Authorize(Policy = PolicyNames.EditModule)]
        public async Task<ActionResult<Models.Product>> Put(int id, [FromBody] Models.Product Product)
        {
            if (Product == null || !ModelState.IsValid || Product.ProductId != id)
            {
                _logger.Log(LogLevel.Error, this, LogFunction.Update, "Invalid Product Update Request {ProductId}", id);
                return BadRequest(new { error = "Invalid product data." });
            }
            if (!IsAuthorizedEntityId(EntityNames.Module, Product.ModuleId))
            {
                _logger.Log(LogLevel.Error, this, LogFunction.Security, "Unauthorized Product Update Attempt {ProductId} {ModuleId}", id, Product.ModuleId);
                return Forbid();
            }
            try
            {
                var product = await _productService.UpdateProductAsync(Product);
                return product == null ? NotFound() : Ok(product);
            }
            catch (ArgumentException)
            {
                _logger.Log(LogLevel.Error, this, LogFunction.Update, "Invalid Product Update Request {ProductId} {ModuleId}", id, Product.ModuleId);
                return BadRequest(new { error = "Invalid product data." });
            }
        }

        // DELETE api/<controller>/5
        [HttpDelete("{id}/{moduleid}")]
        [Authorize(Policy = PolicyNames.EditModule)]
        public async Task Delete(int id, int moduleid)
        {
            Models.Product Product = await _productService.GetProductAsync(id, moduleid);
            if (Product != null && IsAuthorizedEntityId(EntityNames.Module, Product.ModuleId))
            {
                await _productService.DeleteProductAsync(id, Product.ModuleId);
            }
            else
            {
                _logger.Log(LogLevel.Error, this, LogFunction.Security, "Unauthorized Product Delete Attempt {ProductId} {ModuleId}", id, moduleid);
                HttpContext.Response.StatusCode = (int)HttpStatusCode.Forbidden;
            }
        }
    }
}
