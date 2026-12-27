using System;
using System.Threading.Tasks;
using GIBS.Module.Shop.Models;
using GIBS.Module.Shop.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Oqtane.Controllers;
using Oqtane.Infrastructure;
using Oqtane.Shared;

namespace GIBS.Module.Shop.Controllers
{
    [Route(ControllerRoutes.ApiRoute)]
    public class ShopCredentialsController : ModuleControllerBase
    {
        private readonly IShopCredentialsService _credentials;

        public ShopCredentialsController(IShopCredentialsService credentials, ILogManager logger, IHttpContextAccessor accessor) : base(logger, accessor)
        {
            _credentials = credentials;
        }

        [HttpPut("{moduleId}")]
        [Authorize(Policy = PolicyNames.EditModule)]
        public async Task<ActionResult<bool>> Put(int moduleId, [FromBody] ShopCredentials credentials)
        {
            if (!IsAuthorizedEntityId(EntityNames.Module, moduleId))
            {
                return Forbid();
            }
            if (credentials == null)
            {
                return BadRequest();
            }
            try
            {
                await _credentials.UpdateCredentialsAsync(moduleId, credentials);
                return Ok(true);
            }
            catch (UnauthorizedAccessException)
            {
                return Forbid();
            }
            catch (ArgumentException)
            {
                return BadRequest(new { error = "Invalid credential value." });
            }
        }
    }
}
