using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

using NuciDAL.Repositories;

using NuciExtensions;

using NuciLog.Core;

using PersonalLogManager.Api.Models;
using PersonalLogManager.DataAccess.DataObjects;
using PersonalLogManager.Logging;
using PersonalLogManager.Service.Mapping;
using PersonalLogManager.Service.Models;
using PersonalLogManager.Service.TextBuilding;

namespace PersonalLogManager.Service
{
    public class PersonalLogService(
        IPersonalLogTextBuilderFactory logTextBuilder,
        IFileRepository<PersonalLogEntity> repository,
        ILogger logger,
        PersonalLogLimits limits) : IPersonalLogService
    {
        private static int MaxLogIdValue => 1000000000;

        private readonly Random random = new();

        public void StorePersonalLog(StoreLogRequest request)
        {
            IEnumerable<LogInfo> logInfos =
            [
                new(MyLogInfoKey.Template, request.Template),
                new(MyLogInfoKey.Date, request.Date),
                new(MyLogInfoKey.Time, request.Time),
                new(MyLogInfoKey.TimeZone, request.TimeZone),
                new(MyLogInfoKey.ContentLength, PersonalLogValidation.GetContentLength(request.Data)),
                new(MyLogInfoKey.DataKeyCount, PersonalLogValidation.GetDataKeyCount(request.Data))
            ];

            logger.Info(
                MyOperation.StorePersonalLog,
                OperationStatus.Started,
                logInfos);

            string id = null;

            try
            {
                PersonalLogValidation.ValidateData(request.Data, limits);
                id = GenerateUniqueLogId();

                repository.Add(new()
                {
                    Id = id,
                    Date = request.Date,
                    Time = request.Time,
                    TimeZone = request.TimeZone,
                    Template = request.Template,
                    Data = request.Data,
                    CreatedDT = DateTime.UtcNow.ToString("o")
                });

                repository.SaveChanges();
            }
            catch (Exception exception)
            {
                logger.Error(
                    MyOperation.StorePersonalLog,
                    OperationStatus.Failure,
                    exception,
                    logInfos);
                throw;
            }

            logger.Debug(
                MyOperation.StorePersonalLog,
                OperationStatus.Success,
                logInfos,
                new LogInfo(MyLogInfoKey.Identifier, id));
        }

        private string GenerateUniqueLogId()
        {
            string id;

            do
            {
                id = $"L{random.Next(0, MaxLogIdValue):D9}";
            }
            while (repository.ContainsId(id));

            return id;
        }

        public GetLogResponse GetPersonalLogs(GetLogRequest request)
        {
            IEnumerable<LogInfo> logInfos =
            [
                new(MyLogInfoKey.Template, request.Template),
                new(MyLogInfoKey.Date, request.Date),
                new(MyLogInfoKey.Time, request.Time),
                new(MyLogInfoKey.Localisation, request.Localisation),
                new(MyLogInfoKey.Count, request.Count)
            ];

            logger.Info(
                MyOperation.GetPersonalLogs,
                OperationStatus.Started,
                logInfos);

            try
            {
                IEnumerable<PersonalLogEntity> filtered = LoadFilteredLogs(request);

                logger.Debug(
                    MyOperation.GetPersonalLogs,
                    OperationStatus.Success,
                    logInfos,
                    new LogInfo(MyLogInfoKey.Count, filtered.Count()));

                IEnumerable<PersonalLogEntity> sorted = SortLogs(filtered)
                    .Take(request.Count);

                return new()
                {
                    Logs = BuildLogTexts(sorted, request.Localisation)
                };
            }
            catch (Exception exception)
            {
                logger.Error(
                    MyOperation.GetPersonalLogs,
                    OperationStatus.Failure,
                    exception,
                    logInfos);

                throw;
            }
        }

        public GetLogResponse GetPersonalLogsPage(GetLogRequest request, int page, int pageSize)
        {
            PagedResult<string> result = GetPersonalLogs(request, page, pageSize);

            return new GetLogResponse(
                result.Items,
                result.Page,
                result.PageSize,
                result.TotalCount,
                result.TotalPages);
        }

        public PagedResult<string> GetPersonalLogs(GetLogRequest request, int page, int pageSize)
        {
            ValidatePaging(page, pageSize);

            IEnumerable<LogInfo> logInfos =
            [
                new(MyLogInfoKey.Template, request.Template),
                new(MyLogInfoKey.Date, request.Date),
                new(MyLogInfoKey.Time, request.Time),
                new(MyLogInfoKey.Localisation, request.Localisation),
                new(MyLogInfoKey.Page, page),
                new(MyLogInfoKey.PageSize, pageSize)
            ];

            logger.Info(
                MyOperation.GetPersonalLogs,
                OperationStatus.Started,
                logInfos);

            try
            {
                IEnumerable<PersonalLogEntity> sorted = SortLogs(LoadFilteredLogs(request));

                List<string> renderedLogs = [.. BuildLogTexts(sorted, request.Localisation)];

                PagedResult<string> result = PersonalLogPageBudget.GetPage(
                    renderedLogs,
                    page,
                    pageSize,
                    limits);

                logger.Debug(
                    MyOperation.GetPersonalLogs,
                    OperationStatus.Success,
                    logInfos,
                    new LogInfo(MyLogInfoKey.TotalCount, result.TotalCount));

                return result;
            }
            catch (Exception exception)
            {
                logger.Error(
                    MyOperation.GetPersonalLogs,
                    OperationStatus.Failure,
                    exception,
                    logInfos);

                throw;
            }
        }

        private IEnumerable<PersonalLogEntity> LoadFilteredLogs(GetLogRequest request)
        {
            IEnumerable<PersonalLogEntity> logs = repository.GetAll();

            if (!string.IsNullOrWhiteSpace(request.Date))
            {
                logs = logs.Where(log => DoesFieldMatch(log.Date, request.Date, RegexOptions.None));
            }

            if (!string.IsNullOrWhiteSpace(request.Time))
            {
                logs = logs.Where(log => DoesFieldMatch(log.Time, request.Time, RegexOptions.None));
            }

            if (!string.IsNullOrWhiteSpace(request.Template))
            {
                logs = logs.Where(log => DoesFieldMatch(log.Template, request.Template, RegexOptions.None));
            }

            return FilterByRequestData(logs, request.Data);
        }

        private static IEnumerable<PersonalLogEntity> SortLogs(IEnumerable<PersonalLogEntity> logs)
            => logs
                .OrderByDescending(log => log.Date)
                .ThenByDescending(log => log.Time)
                .ThenBy(log => log.Template)
                .ThenBy(log => log.CreatedDT);

        private void ValidatePaging(int page, int pageSize)
        {
            if (page < 1)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(page),
                    page,
                    "The page number must be greater than zero.");
            }

            if (pageSize < 1)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(pageSize),
                    pageSize,
                    "The page size must be greater than zero.");
            }

            if (pageSize > limits.MaxPageSize)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(pageSize),
                    pageSize,
                    "The page size must not exceed the configured maximum.");
            }
        }

        public GetLogByIdResponse GetPersonalLog(string id)
        {
            IEnumerable<LogInfo> logInfos =
            [
                new(MyLogInfoKey.Identifier, id)
            ];

            logger.Info(
                MyOperation.GetPersonalLog,
                OperationStatus.Started,
                logInfos);

            try
            {
                PersonalLogEntity entity = repository.Get(id);

                logger.Debug(
                    MyOperation.GetPersonalLog,
                    OperationStatus.Success,
                    logInfos);

                return MapToResponse(entity);
            }
            catch (Exception exception)
            {
                logger.Error(
                    MyOperation.GetPersonalLog,
                    OperationStatus.Failure,
                    exception,
                    logInfos);

                throw;
            }
        }

        public GetLogBatchResponse GetPersonalLogsByIds(IEnumerable<string> ids)
        {
            List<string> requestedIds = NormaliseIdentifiers(ids);
            List<GetLogByIdResponse> logs = [];
            List<string> missingIds = [];
            List<string> omittedIds = [];
            int responseCharacters = 0;

            logger.Info(
                MyOperation.GetPersonalLogsByIds,
                OperationStatus.Started,
                new LogInfo(MyLogInfoKey.RequestedCount, requestedIds.Count));

            try
            {
                foreach (string id in requestedIds)
                {
                    PersonalLogEntity entity;

                    try
                    {
                        entity = repository.Get(id);
                    }
                    catch (EntityNotFoundException)
                    {
                        missingIds.Add(id);
                        continue;
                    }
                    catch (KeyNotFoundException)
                    {
                        missingIds.Add(id);
                        continue;
                    }

                    GetLogByIdResponse response = MapToResponse(entity);
                    int recordCharacters = PersonalLogResponseSize.EstimateRecordCharacters(response, limits);

                    if (responseCharacters + recordCharacters > limits.MaxResponseCharacters)
                    {
                        omittedIds.Add(id);
                        continue;
                    }

                    logs.Add(response);
                    responseCharacters += recordCharacters;
                }

                logger.Debug(
                    MyOperation.GetPersonalLogsByIds,
                    OperationStatus.Success,
                    new LogInfo(MyLogInfoKey.RequestedCount, requestedIds.Count),
                    new LogInfo(MyLogInfoKey.FoundCount, logs.Count),
                    new LogInfo(MyLogInfoKey.MissingCount, missingIds.Count),
                    new LogInfo(MyLogInfoKey.OmittedCount, omittedIds.Count));

                return new GetLogBatchResponse
                {
                    Logs = logs,
                    MissingIds = missingIds,
                    OmittedIds = omittedIds
                };
            }
            catch (Exception exception)
            {
                logger.Error(
                    MyOperation.GetPersonalLogsByIds,
                    OperationStatus.Failure,
                    exception,
                    new LogInfo(MyLogInfoKey.RequestedCount, requestedIds.Count));
                throw;
            }
        }

        private List<string> NormaliseIdentifiers(IEnumerable<string> ids)
        {
            if (ids is null)
            {
                throw new ArgumentNullException(nameof(ids));
            }

            List<string> requestedIds = [];
            HashSet<string> seenIds = new(StringComparer.OrdinalIgnoreCase);

            foreach (string id in ids)
            {
                if (id is null || string.IsNullOrWhiteSpace(id))
                {
                    throw new ArgumentException("Identifiers must not be blank.", nameof(ids));
                }

                string trimmedId = id.Trim();

                if (seenIds.Add(trimmedId))
                {
                    requestedIds.Add(trimmedId);
                }
            }

            if (requestedIds.Count == 0)
            {
                throw new ArgumentException("At least one identifier is required.", nameof(ids));
            }

            if (requestedIds.Count > limits.MaxBatchIdentifiers)
            {
                throw new ArgumentException(
                    $"The number of identifiers must not exceed {limits.MaxBatchIdentifiers}.",
                    nameof(ids));
            }

            return requestedIds;
        }

        private static GetLogByIdResponse MapToResponse(PersonalLogEntity entity)
        {
            GetLogByIdResponse response = new()
            {
                Id = entity.Id,
                Date = entity.Date,
                Time = entity.Time,
                TimeZone = entity.TimeZone,
                Template = entity.Template,
                CreatedDateTime = entity.CreatedDT,
                UpdatedDateTime = entity.UpdatedDT
            };

            if (entity.Data is not null)
            {
                response.Data = entity.Data;
            }
            else
            {
                response.Data = [];
            }

            return response;
        }

        private IEnumerable<PersonalLogEntity> FilterByRequestData(
            IEnumerable<PersonalLogEntity> logs,
            Dictionary<string, string> requestedData)
        {
            if (requestedData is null || requestedData.Count == 0)
            {
                return logs;
            }

            foreach (KeyValuePair<string, string> requestedPair in requestedData)
            {
                PersonalLogFilterPattern pattern = PersonalLogFilterPattern.Create(
                    requestedPair.Value,
                    RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
                    limits);

                logs = logs.Where(log =>
                    log.Data is not null &&
                    log.Data.TryGetValue(requestedPair.Key, out string existingValue) &&
                    existingValue is not null &&
                    pattern.IsMatch(existingValue));
            }

            return logs;
        }

        private IEnumerable<string> BuildLogTexts(IEnumerable<PersonalLogEntity> logs, string localisation)
        {
            List<string> logTexts = [];

            if (EnumerableExt.IsNullOrEmpty(logs))
            {
                return [];
            }

            string lastLogId = null;

            try
            {
                foreach (PersonalLogEntity log in logs)
                {
                    lastLogId = log.Id;
                    logTexts.Add($"{log.Id} {logTextBuilder.BuildLogText(log.ToDomainModel(), localisation)}");
                }
            }
            catch (Exception exception)
            {
                throw new InvalidOperationException(
                    $"An error occurred while building log text for {lastLogId}.",
                    exception);
            }

            return logTexts;
        }

        public void UpdatePersonalLog(UpdateLogRequest request)
        {
            PersonalLogValidation.ValidateData(request.Data, limits);

            IEnumerable<LogInfo> logInfos =
            [
                new(MyLogInfoKey.Identifier, request.Identifier),
                new(MyLogInfoKey.Date, request.Date),
                new(MyLogInfoKey.Time, request.Time),
                new(MyLogInfoKey.TimeZone, request.TimeZone),
                new(MyLogInfoKey.Template, request.Template),
                new(MyLogInfoKey.ContentLength, PersonalLogValidation.GetContentLength(request.Data)),
                new(MyLogInfoKey.DataKeyCount, PersonalLogValidation.GetDataKeyCount(request.Data))
            ];

            logger.Info(
                MyOperation.UpdatePersonalLog,
                OperationStatus.Started,
                logInfos);

            try
            {
                PersonalLogEntity personalLog = repository.Get(request.Identifier);

                if (request.Date is not null)
                {
                    personalLog.Date = request.Date;
                }

                if (request.Time is not null)
                {
                    personalLog.Time = request.Time;
                }

                if (request.TimeZone is not null)
                {
                    personalLog.TimeZone = request.TimeZone;
                }

                if (request.Template is not null)
                {
                    personalLog.Template = request.Template;
                }

                if (request.Data is not null)
                {
                    Dictionary<string, string> updatedData = BuildUpdatedData(personalLog.Data, request.Data);
                    PersonalLogValidation.ValidateData(updatedData, limits);
                    personalLog.Data = updatedData;
                }

                personalLog.UpdatedDT = DateTime.UtcNow.ToString("o");

                repository.Update(personalLog);
                repository.SaveChanges();

                logger.Debug(
                    MyOperation.UpdatePersonalLog,
                    OperationStatus.Success,
                    logInfos);
            }
            catch (Exception exception)
            {
                logger.Error(
                    MyOperation.UpdatePersonalLog,
                    OperationStatus.Failure,
                    exception,
                    logInfos);

                throw;
            }
        }

        private static Dictionary<string, string> BuildUpdatedData(
            Dictionary<string, string> existingData,
            Dictionary<string, string> requestedData)
        {
            Dictionary<string, string> updatedData = [];

            if (existingData is not null)
            {
                foreach (KeyValuePair<string, string> pair in existingData)
                {
                    updatedData[pair.Key] = pair.Value;
                }
            }

            if (requestedData is not null)
            {
                foreach (KeyValuePair<string, string> pair in requestedData)
                {
                    updatedData[pair.Key] = pair.Value;
                }
            }

            return updatedData;
        }

        public void DeletePersonalLog(DeleteLogRequest request)
        {
            IEnumerable<LogInfo> logInfos =
            [
                new(MyLogInfoKey.Identifier, request.Identifier)
            ];

            logger.Info(
                MyOperation.DeletePersonalLog,
                OperationStatus.Started,
                logInfos);

            try
            {
                repository.Remove(request.Identifier);
                repository.SaveChanges();
            }
            catch (Exception exception)
            {
                logger.Error(
                    MyOperation.DeletePersonalLog,
                    OperationStatus.Failure,
                    exception,
                    logInfos);

                throw;
            }

            logger.Debug(
                MyOperation.DeletePersonalLog,
                OperationStatus.Success,
                logInfos);
        }

        private bool DoesFieldMatch(
            string input,
            string pattern,
            RegexOptions options)
        {
            if (input is null || pattern is null)
            {
                return false;
            }

            PersonalLogFilterPattern filterPattern = PersonalLogFilterPattern.Create(
                pattern,
                options | RegexOptions.CultureInvariant,
                limits);

            return filterPattern.IsMatch(input);
        }
    }
}