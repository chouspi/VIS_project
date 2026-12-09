using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace ServisniEvidence.Connections
{
    public class JsonUnitOfWork : IUnitOfWork
    {
        internal static readonly JsonSerializerOptions ReadOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        };

        internal static readonly JsonSerializerOptions WriteOptions = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };

        private static readonly JsonSerializerOptions FileWriteOptions = new JsonSerializerOptions
        {
            WriteIndented = true
        };

        private readonly Mutex fileMutex;
        private bool transactionStarted;
        private bool disposed;

        public string FilePath { get; }
        public JsonObject Document { get; }

        public JsonUnitOfWork(string filePath)
        {
            FilePath = Path.GetFullPath(filePath);
            byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(FilePath.ToUpperInvariant()));
            fileMutex = new Mutex(false, @"Local\ServisniEvidence.Json." + Convert.ToHexString(hash));

            try
            {
                try
                {
                    if (!fileMutex.WaitOne(TimeSpan.FromSeconds(5)))
                    {
                        throw new IOException("JSON úložiště právě používá jiná operace. Zkuste to znovu.");
                    }
                }
                catch (AbandonedMutexException)
                {
                    // Predchozi proces skoncil predcasne, soubor ma posledni uplny zapis.
                }

                try
                {
                    if (File.Exists(FilePath))
                    {
                        JsonNode? parsed = JsonNode.Parse(File.ReadAllText(FilePath));
                        JsonObject? obj = parsed as JsonObject;
                        if (obj == null)
                        {
                            throw new JsonException("JSON soubor musí obsahovat kořenový objekt.");
                        }

                        Document = obj;
                    }
                    else
                    {
                        Document = new JsonObject();
                    }
                }
                catch
                {
                    fileMutex.ReleaseMutex();
                    throw;
                }
            }
            catch
            {
                fileMutex.Dispose();
                throw;
            }
        }

        public JsonArray GetArray(string sectionName)
        {
            JsonArray? array = Document[sectionName] as JsonArray;
            if (array == null)
            {
                array = new JsonArray();
                Document[sectionName] = array;
            }

            return array;
        }

        public void BeginTransaction()
        {
            transactionStarted = true;
        }

        public void Save()
        {
            if (!transactionStarted)
            {
                WriteToFile();
            }
        }

        public void Commit()
        {
            if (transactionStarted)
            {
                WriteToFile();
                transactionStarted = false;
            }
        }

        private void WriteToFile()
        {
            string tempPath = FilePath + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                File.WriteAllText(tempPath, Document.ToJsonString(FileWriteOptions));
                File.Move(tempPath, FilePath, true);
            }
            finally
            {
                File.Delete(tempPath);
            }
        }

        public void Dispose()
        {
            if (disposed)
            {
                return;
            }

            disposed = true;
            fileMutex.ReleaseMutex();
            fileMutex.Dispose();
        }
    }
}
