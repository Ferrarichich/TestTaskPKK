using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using TestTaskPKK.Models;

namespace TestTaskPKK.Services
{
    public class FileParserService
    {
        private const string Klimov = "Климов Сергей Александрович";

        public IEnumerable<ResponsibleStat> Parse(string rkkPath, string appealPath)
        {
            var dict = new Dictionary<string, ResponsibleStat>();

            ParseSingle(rkkPath, dict, isRkk: true);
            ParseSingle(appealPath, dict, isRkk: false);

            return dict.Values;
        }

        public static string NormalizeFullName(string fullName)
        {
            if (string.IsNullOrWhiteSpace(fullName))
                return fullName;

            // убрать скобки
            fullName = Regex.Replace(fullName, @"\s*\(.*?\)", "").Trim();

            // если уже Фамилия И.О.
            if (Regex.IsMatch(fullName, @"^[А-ЯЁ][а-яё]+(\s+[А-ЯЁ]\.[А-ЯЁ]\.)$"))
                return fullName;

            var parts = fullName.Split([' '], StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length < 2)
                return fullName;

            var lastName = parts[0];
            var initials = string.Join(
                "",
                parts.Skip(1)
                     .Where(p => char.IsLetter(p[0]))
                     .Select(p => $"{p[0]}.")
            );

            return $"{lastName} {initials}";
        }

        private void ParseSingle(string path, Dictionary<string, ResponsibleStat> dict, bool isRkk)
        {
            foreach (var line in File.ReadLines(path))
            {
                if (string.IsNullOrWhiteSpace(line)) continue;

                var parts = line.Split('\t');
                if (parts.Length < 2) continue;

                var manager = parts[0].Trim();
                var executors = parts[1]
                    .Split([';'], StringSplitOptions.RemoveEmptyEntries)
                    .Select(x => x.Trim())
                    .ToList();

                var responsible = manager == Klimov && executors.Any()
                    ? executors.First()
                    : manager;

                var normalized = NormalizeFullName(responsible);

                if (!dict.TryGetValue(normalized, out var stat))
                {
                    stat = new ResponsibleStat { FullName = normalized };
                    dict[normalized] = stat;
                }


                if (isRkk) stat.RkkCount++;
                else stat.AppealCount++;
            }
        }
    }
}
