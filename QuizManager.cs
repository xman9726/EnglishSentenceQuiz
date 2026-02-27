using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using ClosedXML.Excel;

namespace EnglishQuizApp
{
    public class QuizStep
    {
        public string Korean { get; set; }
        public string English { get; set; }
        public List<string> WordBank { get; set; }

        public QuizStep(string kor, string eng)
        {
            Korean = kor;
            English = eng;
            // 문장을 단어로 쪼개고 무작위 섞기
            WordBank = eng.Replace(".", " .")
                          .Split(' ', StringSplitOptions.RemoveEmptyEntries)
                          .OrderBy(x => Guid.NewGuid()).ToList();
        }
    }

    public class QuizManager
    {
        private List<QuizStep> _steps = new();
        private int _currentIndex = 0;

        public int TotalSteps => _steps.Count;
        public int CurrentLevel => _currentIndex + 1;
        public bool IsLoaded => _steps.Count > 0;

        // 엑셀 파일 불러오기 로직
        public bool LoadFromExcel(string filePath)
        {
            try
            {
                _steps.Clear();
                _currentIndex = 0;

                using var workbook = new XLWorkbook(filePath);
                var worksheet = workbook.Worksheet(1);

                // 헤더(1행)를 제외하고 데이터가 있는 행만 가져옵니다.
                var rows = worksheet.RangeUsed().RowsUsed().Skip(1);

                foreach (var row in rows)
                {
                    // 제공해주신 파일 기준: 
                    // B열(Cell 2)이 한글 문장
                    // C열(Cell 3)이 영어 문장
                    string kor = row.Cell(2).GetValue<string>();
                    string eng = row.Cell(3).GetValue<string>();

                    // 데이터가 비어있지 않은 경우에만 추가
                    if (!string.IsNullOrWhiteSpace(kor) && !string.IsNullOrWhiteSpace(eng))
                    {
                        _steps.Add(new QuizStep(kor, eng));
                    }
                }
                return _steps.Count > 0;
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show("엑셀 읽기 오류: " + ex.Message);
                return false;
            }
        }

        public QuizStep GetCurrentStep() => _steps[_currentIndex];

        public bool NextLevel()
        {
            if (_currentIndex < _steps.Count - 1)
            {
                _currentIndex++;
                return true;
            }
            return false;
        }

        // 이미지 경로 결정 (주제별 매칭 로직 필요 시 수정 가능)
        public string GetImagePath() => "Images/Default.jpg";
    }
}