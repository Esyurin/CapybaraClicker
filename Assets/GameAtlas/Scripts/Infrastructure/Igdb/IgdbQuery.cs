using System.Collections.Generic;
using System.Text;

namespace GameAtlas.Infrastructure.Igdb
{
    // 사용자 입력을 Apicalypse 쿼리에 안전하게 넣는 도우미
    public static class IgdbQuery
    {
        public const int MaxSearchLength = 80;

        // 검색어에서 따옴표·역슬래시·세미콜론·제어 문자를 걸러 문자열 리터럴로 만든다
        public static string Quote(string text)
        {
            // 길이를 자르고 위험한 문자를 바꾼다
            string source = (text ?? "").Trim();
            if (source.Length > MaxSearchLength)
            {
                source = source.Substring(0, MaxSearchLength);
            }

            StringBuilder builder = new StringBuilder(source.Length + 2);
            builder.Append('"');
            foreach (char c in source)
            {
                if (c == '"' || c == '\\' || c == ';' || char.IsControl(c))
                {
                    builder.Append(' ');
                    continue;
                }

                builder.Append(c);
            }

            builder.Append('"');
            return builder.ToString();
        }

        // 숫자 ID 목록을 (1,2,3) 꼴로 만든다
        public static string IdList(IEnumerable<long> ids)
        {
            return "(" + string.Join(",", ids) + ")";
        }
    }
}
