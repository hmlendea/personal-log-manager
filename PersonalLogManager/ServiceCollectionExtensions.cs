using System;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using NuciDAL.Repositories;

using NuciLog;
using NuciLog.Core;

using NuciText.Normalisation;
using NuciText.Obfuscation;

using PersonalLogManager.Configuration;
using PersonalLogManager.DataAccess.DataObjects;
using PersonalLogManager.Mcp;
using PersonalLogManager.Service;
using PersonalLogManager.Service.TextBuilding;

namespace PersonalLogManager
{
    public static class ServiceCollectionExtensions
    {
        public static IServiceCollection AddConfigurations(
            this IServiceCollection services,
            IConfiguration configuration)
        {
            DataStoreSettings dataStoreSettings = new();
            SecuritySettings securitySettings = new();
            LimitsSettings limitsSettings = new();
            LanguageSettings languageSettings = new();

            configuration.Bind(nameof(dataStoreSettings), dataStoreSettings);
            configuration.Bind(nameof(securitySettings), securitySettings);
            configuration.Bind(nameof(limitsSettings), limitsSettings);
            configuration.Bind(nameof(languageSettings), languageSettings);

            ValidateLimits(limitsSettings);
            ValidateLanguageSettings(languageSettings);

            return services
                .AddSingleton(dataStoreSettings)
                .AddSingleton(securitySettings)
                .AddSingleton(CreatePersonalLogLimits(limitsSettings))
                .AddSingleton(languageSettings)
                .AddNuciLoggerSettings(configuration);
        }

        public static IServiceCollection AddCustomServices(this IServiceCollection services)
        {
            services
                .AddSingleton<IFileRepository<PersonalLogEntity>>(sp =>
                    new JsonRepository<PersonalLogEntity>(
                        sp.GetRequiredService<DataStoreSettings>().LogStorePath))
                .AddSingleton<IPersonalLogTextBuilderFactory, PersonalLogTextBuilderFactory>()
                .AddSingleton<IPersonalLogService, PersonalLogService>()
                .AddSingleton<INuciTextNormaliser, NuciTextNormaliser>()
                .AddSingleton<INuciTextObfuscator, NuciTextObfuscator>()
                .AddSingleton<ILogger, NuciLogger>();

            services
                .AddMcpServer()
                .WithHttpTransport()
                .WithTools<PersonalLogTools>();

            return services;
        }

        private static void ValidateLimits(LimitsSettings limits)
        {
            EnsurePositive(limits.MaxContentLength, nameof(LimitsSettings.MaxContentLength));
            EnsurePositive(limits.MaxSummaryLength, nameof(LimitsSettings.MaxSummaryLength));
            EnsurePositive(limits.MaxResponseCharacters, nameof(LimitsSettings.MaxResponseCharacters));
            EnsurePositive(limits.MaxFullMemoryPageCharacters, nameof(LimitsSettings.MaxFullMemoryPageCharacters));
            EnsurePositive(limits.MaxSummaryPageCharacters, nameof(LimitsSettings.MaxSummaryPageCharacters));
            EnsurePositive(limits.RecordMetadataReserveCharacters, nameof(LimitsSettings.RecordMetadataReserveCharacters));
            EnsurePositive(limits.MaxTagsPerMemory, nameof(LimitsSettings.MaxTagsPerMemory));
            EnsurePositive(limits.MaxTagLength, nameof(LimitsSettings.MaxTagLength));
            EnsurePositive(limits.DefaultPageSize, nameof(LimitsSettings.DefaultPageSize));
            EnsurePositive(limits.MaxPageSize, nameof(LimitsSettings.MaxPageSize));
            EnsurePositive(limits.MaxBatchIdentifiers, nameof(LimitsSettings.MaxBatchIdentifiers));
            EnsurePositive(limits.MaxSearchPatternLength, nameof(LimitsSettings.MaxSearchPatternLength));

            if (limits.DefaultPageSize > limits.MaxPageSize)
            {
                throw new InvalidOperationException(
                    "The limitsSettings:DefaultPageSize limit must not exceed limitsSettings:MaxPageSize.");
            }

            if (limits.MaxFullMemoryPageCharacters > limits.MaxResponseCharacters)
            {
                throw new InvalidOperationException(
                    "The limitsSettings:MaxFullMemoryPageCharacters limit must not exceed limitsSettings:MaxResponseCharacters.");
            }

            if (limits.MaxSummaryPageCharacters > limits.MaxResponseCharacters)
            {
                throw new InvalidOperationException(
                    "The limitsSettings:MaxSummaryPageCharacters limit must not exceed limitsSettings:MaxResponseCharacters.");
            }

            if (limits.MaxContentLength + limits.RecordMetadataReserveCharacters > limits.MaxFullMemoryPageCharacters)
            {
                throw new InvalidOperationException(
                    "The limitsSettings:MaxContentLength and limitsSettings:RecordMetadataReserveCharacters limits must fit within limitsSettings:MaxFullMemoryPageCharacters.");
            }

            if (limits.SearchTimeoutMilliseconds < 1 || limits.SearchTimeoutMilliseconds > 5000)
            {
                throw new InvalidOperationException(
                    "The limitsSettings:SearchTimeoutMilliseconds limit must be between 1 and 5000 inclusive.");
            }
        }

        private static void ValidateLanguageSettings(LanguageSettings settings)
        {
            if (settings.IsLanguageEnforced && string.IsNullOrWhiteSpace(settings.Language))
            {
                throw new InvalidOperationException(
                    "The languageSettings:Language value is required when languageSettings:IsLanguageEnforced is true.");
            }
        }

        private static void EnsurePositive(int value, string name)
        {
            if (value <= 0)
            {
                throw new InvalidOperationException($"The limitsSettings:{name} limit must be greater than zero.");
            }
        }

        private static PersonalLogLimits CreatePersonalLogLimits(LimitsSettings settings) => new()
        {
            MaxContentLength = settings.MaxContentLength,
            MaxSummaryLength = settings.MaxSummaryLength,
            MaxResponseCharacters = settings.MaxResponseCharacters,
            MaxFullMemoryPageCharacters = settings.MaxFullMemoryPageCharacters,
            MaxSummaryPageCharacters = settings.MaxSummaryPageCharacters,
            RecordMetadataReserveCharacters = settings.RecordMetadataReserveCharacters,
            MaxTagsPerMemory = settings.MaxTagsPerMemory,
            MaxTagLength = settings.MaxTagLength,
            DefaultPageSize = settings.DefaultPageSize,
            MaxPageSize = settings.MaxPageSize,
            MaxBatchIdentifiers = settings.MaxBatchIdentifiers,
            MaxSearchPatternLength = settings.MaxSearchPatternLength,
            SearchTimeoutMilliseconds = settings.SearchTimeoutMilliseconds
        };
    }
}
