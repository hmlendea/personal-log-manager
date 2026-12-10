using NuciLog.Core;

namespace PersonalLogManager.Logging
{
    public sealed class MyOperation : Operation
    {
        public static Operation StorePersonalLog => new MyOperation(nameof(StorePersonalLog));

        public static Operation GetPersonalLogs => new MyOperation(nameof(GetPersonalLogs));

        public static Operation GetPersonalLog => new MyOperation(nameof(GetPersonalLog));

        public static Operation GetPersonalLogsByIds => new MyOperation(nameof(GetPersonalLogsByIds));

        public static Operation UpdatePersonalLog => new MyOperation(nameof(UpdatePersonalLog));

        public static Operation DeletePersonalLog => new MyOperation(nameof(DeletePersonalLog));

        private MyOperation(string name) : base(name) { }
    }
}
