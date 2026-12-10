using System;
using System.Collections.Generic;
using System.Linq;

using Microsoft.AspNetCore.Mvc;

using NuciAPI.Controllers;

using PersonalLogManager.Api.Models;
using PersonalLogManager.Configuration;
using PersonalLogManager.Service;

namespace PersonalLogManager.Api.Controllers
{
    [Route("[controller]")]
    [ApiController]
    public class PersonalLogController(
        IPersonalLogService service,
        SecuritySettings securitySettings,
        PersonalLogLimits limits) : NuciApiController
    {
        private NuciApiAuthorisation Authorisation => NuciApiAuthorisation.ApiKey(securitySettings.ApiKey);

        [HttpPost]
        public ActionResult AddPersonalLog([FromBody] StoreLogRequest request)
        {
            try
            {
                return ProcessRequest(
                    request,
                    () => service.StorePersonalLog(request),
                    Authorisation);
            }
            catch (ArgumentException exception)
            {
                return new BadRequestObjectResult(exception.Message);
            }
        }

        [HttpGet]
        public ActionResult GetPersonalLogs([FromQuery] GetLogRequest request)
        {
            bool isPaginated = request.Page is not null || request.PageSize is not null;

            int page = 1;

            if (request.Page is not null)
            {
                page = request.Page.Value;
            }

            int pageSize = request.Count;

            if (request.PageSize is not null)
            {
                pageSize = request.PageSize.Value;
            }
            else if (isPaginated)
            {
                pageSize = limits.DefaultPageSize;
            }

            if (isPaginated && (pageSize < 1 || pageSize > limits.MaxPageSize))
            {
                return new BadRequestObjectResult(
                    $"The page size must be between 1 and {limits.MaxPageSize}.");
            }

            try
            {
                return ProcessRequest(
                    request,
                    () => BuildResponse(request, page, pageSize, isPaginated),
                    Authorisation);
            }
            catch (ArgumentException exception)
            {
                return new BadRequestObjectResult(exception.Message);
            }
        }

        [HttpGet("batch")]
        public ActionResult GetPersonalLogsByIds([FromQuery(Name = "ids")] IEnumerable<string> ids)
        {
            GetLogBatchRequest request = new()
            {
                Ids = SplitIdentifiers(ids)
            };

            try
            {
                return ProcessRequest(
                    request,
                    () => service.GetPersonalLogsByIds(request.Ids),
                    Authorisation);
            }
            catch (ArgumentException exception)
            {
                return new BadRequestObjectResult(exception.Message);
            }
        }

        [HttpGet("{id}")]
        public ActionResult GetPersonalLog([FromRoute] string id)
            => ProcessRequest(
                new GetLogByIdRequest()
                {
                    Identifier = id
                },
                () => service.GetPersonalLog(id), Authorisation);

        [HttpPut("{id}")]
        public ActionResult UpdatePersonalLog(
            [FromRoute] string id,
            [FromBody] UpdateLogRequest request)
        {
            request.Identifier = id;

            try
            {
                return ProcessRequest(request, () => service.UpdatePersonalLog(request), Authorisation);
            }
            catch (ArgumentException exception)
            {
                return new BadRequestObjectResult(exception.Message);
            }
        }

        [HttpDelete("{id}")]
        public ActionResult DeletePersonalLog([FromRoute] string id)
        {
            DeleteLogRequest request = new() { Identifier = id };

            return ProcessRequest(request, () => service.DeletePersonalLog(request), Authorisation);
        }

        private GetLogResponse BuildResponse(
            GetLogRequest request,
            int page,
            int pageSize,
            bool isPaginated)
        {
            if (!isPaginated)
            {
                // The legacy count path stays exempt from the response budget and the page-size ceiling.
                GetLogResponse legacyResponse = service.GetPersonalLogs(request);

                return new GetLogResponse(
                    legacyResponse.Logs,
                    1,
                    request.Count,
                    legacyResponse.Count,
                    0);
            }

            return service.GetPersonalLogsPage(request, page, pageSize);
        }

        private static IEnumerable<string> SplitIdentifiers(IEnumerable<string> ids)
        {
            List<string> identifiers = [];

            if (ids is null)
            {
                return identifiers;
            }

            foreach (string value in ids)
            {
                if (value is null)
                {
                    identifiers.Add(null);
                    continue;
                }

                identifiers.AddRange(value.Split(',', StringSplitOptions.None));
            }

            return identifiers;
        }
    }
}
