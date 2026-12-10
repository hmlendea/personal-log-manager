using NuciLog.Core;

namespace PersonalLogManager.Logging
{
    public sealed class MyLogInfoKey : LogInfoKey
    {
        public static LogInfoKey Identifier => new MyLogInfoKey(nameof(Identifier));

        public static LogInfoKey Template => new MyLogInfoKey(nameof(Template));

        public static LogInfoKey Date => new MyLogInfoKey(nameof(Date));

        public static LogInfoKey Time => new MyLogInfoKey(nameof(Time));

        public static LogInfoKey TimeZone => new MyLogInfoKey(nameof(TimeZone));

        public static LogInfoKey Localisation => new MyLogInfoKey(nameof(Localisation));

        public static LogInfoKey ContentLength => new MyLogInfoKey(nameof(ContentLength));

        public static LogInfoKey DataKeyCount => new MyLogInfoKey(nameof(DataKeyCount));

        public static LogInfoKey Count => new MyLogInfoKey(nameof(Count));

        public static LogInfoKey Page => new MyLogInfoKey(nameof(Page));

        public static LogInfoKey PageSize => new MyLogInfoKey(nameof(PageSize));

        public static LogInfoKey TotalCount => new MyLogInfoKey(nameof(TotalCount));

        public static LogInfoKey RequestedCount => new MyLogInfoKey(nameof(RequestedCount));

        public static LogInfoKey FoundCount => new MyLogInfoKey(nameof(FoundCount));

        public static LogInfoKey MissingCount => new MyLogInfoKey(nameof(MissingCount));

        public static LogInfoKey OmittedCount => new MyLogInfoKey(nameof(OmittedCount));

        private MyLogInfoKey(string name) : base(name) { }
    }
}
