using System;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;

namespace DimTide.Services
{
    [DataContract]
    public sealed class AppState
    {
        [DataMember(Name = "version")]
        public int Version { get; set; }

        [DataMember(Name = "mode")]
        public int Mode { get; set; }

        [DataMember(Name = "scheduleKind")]
        public int ScheduleKind { get; set; }

        [DataMember(Name = "durationTicks")]
        public long DurationTicks { get; set; }

        [DataMember(Name = "absoluteText")]
        public string AbsoluteText { get; set; }

        [DataMember(Name = "note")]
        public string Note { get; set; }

        [DataMember(Name = "miniMode")]
        public bool MiniMode { get; set; }

        [DataMember(Name = "miniLeft")]
        public double MiniLeft { get; set; }

        [DataMember(Name = "miniTop")]
        public double MiniTop { get; set; }

        [DataMember(Name = "hasMiniPosition")]
        public bool HasMiniPosition { get; set; }

        [DataMember(Name = "dueUtcTicks")]
        public long DueUtcTicks { get; set; }
    }

    public sealed class StateStore
    {
        private readonly string filePath;

        public StateStore()
        {
            string folder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "DimTide");
            Directory.CreateDirectory(folder);
            filePath = Path.Combine(folder, "state.json");
        }

        public string FilePath { get { return filePath; } }

        public AppState Load()
        {
            try
            {
                if (!File.Exists(filePath))
                    return new AppState();

                using (FileStream stream = File.OpenRead(filePath))
                {
                    DataContractJsonSerializer serializer =
                        new DataContractJsonSerializer(typeof(AppState));
                    return serializer.ReadObject(stream) as AppState ?? new AppState();
                }
            }
            catch
            {
                // A damaged preferences file must never prevent cancellation UI.
                return new AppState();
            }
        }

        public void Save(AppState state)
        {
            string temporary = filePath + ".tmp";
            try
            {
                state.Version = 2;
                DataContractJsonSerializer serializer =
                    new DataContractJsonSerializer(typeof(AppState));
                using (FileStream stream = File.Create(temporary))
                {
                    serializer.WriteObject(stream, state);
                }
                File.Copy(temporary, filePath, true);
            }
            finally
            {
                if (File.Exists(temporary))
                    File.Delete(temporary);
            }
        }
    }
}
