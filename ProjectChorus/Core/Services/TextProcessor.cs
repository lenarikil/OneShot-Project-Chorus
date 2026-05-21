using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using ProjectChorus.Core.Interfaces;

namespace ProjectChorus.Core.Services
{
    /// <summary>
    /// Реализация обработчика текста
    /// </summary>
    public class TextProcessor : ITextProcessor
    {
        /// <summary>
        /// Разделяет текст на фрагменты по управляющим последовательностям
        /// </summary>
        public List<string> SplitFragmentsByControlNext(string text)
        {
            if (string.IsNullOrEmpty(text))
                return new List<string>();

            var fragments = new List<string>();
            var sb = new StringBuilder();

            for (int i = 0; i < text.Length; i++)
            {
                char ch = text[i];

                if (ch == '\\' && i + 1 < text.Length)
                {
                    char next = text[i + 1];

                    // Разделитель фрагмента: \>
                    if (next == '>')
                    {
                        fragments.Add(sb.ToString());
                        sb.Clear();
                        i++; // пропускаем '>'
                        continue;
                    }

                    // Паузы/ожидания: \. и \|
                    if (next == '.' || next == '|')
                    {
                        i++;
                        continue;
                    }

                    // Перенос: \n
                    if (next == 'n')
                    {
                        sb.Append('\n');
                        i++;
                        continue;
                    }

                    // Маркер имени игрока \p — игнорируем
                    if (next == 'p')
                    {
                        i++;
                        continue;
                    }

                    // Цвет \cX — игнорируем целиком
                    if (next == 'c')
                    {
                        if (i + 2 < text.Length && char.IsDigit(text[i + 2]))
                            i += 2;
                        else
                            i++; // просто пропускаем \c
                        continue;
                    }

                    // Переменная \v[123] — игнорируем всю конструкцию
                    if (next == 'v')
                    {
                        int j = i + 2;
                        if (j < text.Length && text[j] == '[')
                        {
                            j++;
                            while (j < text.Length && text[j] != ']') j++;
                            i = (j < text.Length) ? j : j - 1;
                            continue;
                        }
                        i++; // просто \v — пропускаем
                        continue;
                    }

                    // Портрет/ник \@name — пропускаем до пробела/слэша
                    if (next == '@')
                    {
                        int j = i + 2;
                        while (j < text.Length && !char.IsWhiteSpace(text[j]) && text[j] != '\\') j++;
                        i = j - 1;
                        continue;
                    }

                    // По умолчанию: это неуправляющий \X — отбросим сам слеш, оставим символ
                    i++; // съели слеш
                    if (i < text.Length)
                        sb.Append(text[i]);
                    continue;
                }

                // Обычный символ
                sb.Append(ch);
            }

            fragments.Add(sb.ToString());
            
            // Убираем пустые хвосты
            for (int k = fragments.Count - 1; k >= 0; k--)
            {
                if (string.IsNullOrEmpty(fragments[k]))
                    fragments.RemoveAt(k);
            }
            
            return fragments;
        }

        /// <summary>
        /// Очищает текст от управляющих последовательностей для использования в качестве ключа
        /// </summary>
        public string CleanTextForAudio(string text)
        {
            if (string.IsNullOrEmpty(text))
                return string.Empty;

            // Получаем фрагменты (парсер убирает управляющие конструкции)
            var frags = SplitFragmentsByControlNext(text);

            // Склеиваем фрагменты в единый текст для ключа и нормализуем
            var joined = string.Join(" ", frags ?? new List<string>());
            return NormalizeForBank(joined);
        }

        /// <summary>
        /// Нормализует текст для банка данных
        /// </summary>
        public string NormalizeForBank(string s)
        {
            if (string.IsNullOrEmpty(s))
                return string.Empty;

            // Заменим literal \n и реальные переводы строки на пробел
            s = s.Replace("\\n", " ");
            s = s.Replace("\r\n", " ").Replace("\n", " ").Replace("\r", " ");

            // Удаляем цветовые коды \cX и переменные \v[123]
            s = Regex.Replace(s, @"\\c\d", "");
            s = Regex.Replace(s, @"\\v\[\d+\]", "");

            // Удаляем одиночные квадратные скобки с одной цифрой: [2]
            s = Regex.Replace(s, @"\[\d\]", "");

            // Удаляем маркеры имени/портрета @name оставшиеся слэши и прочие escape-последовательности
            s = Regex.Replace(s, @"\\[@>.\|p]", "");
            s = s.Replace("\\", "");

            // Нормализация пробелов
            s = Regex.Replace(s, @"\s+", " ").Trim();

            return s;
        }
    }
}
