using System.Collections.Generic;

using PersonalLogManager.Service.Models;

namespace PersonalLogManager.Service
{
    public static class PersonalLogPageBudget
    {
        public static int EstimateCharacters(string renderedText, PersonalLogLimits limits)
            => renderedText.Length + limits.RecordMetadataReserveCharacters;

        public static List<List<string>> GroupIntoPages(
            IEnumerable<string> renderedLogs,
            int pageSize,
            PersonalLogLimits limits)
        {
            List<List<string>> pages = [];
            List<string> currentPage = [];
            int currentCharacters = 0;

            foreach (string renderedLog in renderedLogs)
            {
                int estimatedCharacters = EstimateCharacters(renderedLog, limits);

                if (currentPage.Count > 0 &&
                    (currentPage.Count >= pageSize ||
                     currentCharacters + estimatedCharacters > limits.MaxFullMemoryPageCharacters))
                {
                    pages.Add(currentPage);
                    currentPage = [];
                    currentCharacters = 0;
                }

                currentPage.Add(renderedLog);
                currentCharacters += estimatedCharacters;
            }

            if (currentPage.Count > 0)
            {
                pages.Add(currentPage);
            }

            return pages;
        }

        public static PagedResult<string> GetPage(
            List<string> renderedLogs,
            int page,
            int pageSize,
            PersonalLogLimits limits)
        {
            List<List<string>> pages = GroupIntoPages(renderedLogs, pageSize, limits);

            List<string> items = [];

            if (page >= 1 && page <= pages.Count)
            {
                items = pages[page - 1];
            }

            return new PagedResult<string>(items, page, pageSize, renderedLogs.Count, pages.Count);
        }
    }
}
