using ClosedXML.Excel;
using System;

namespace EnglishQuizApp
{
    public class ExcelService
    {
        public void ExportResult(string theme, int level)
        {
            try
            {
                using var workbook = new XLWorkbook();
                var ws = workbook.Worksheets.Add("LearningLog");

                // 엑셀 헤더 작성
                ws.Cell(1, 1).Value = "완료 날짜";
                ws.Cell(1, 2).Value = "학습 주제";
                ws.Cell(1, 3).Value = "최종 단계";

                // 데이터 입력
                ws.Cell(2, 1).Value = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
                ws.Cell(2, 2).Value = theme;
                ws.Cell(2, 3).Value = level;

                ws.Columns().AdjustToContents();
                workbook.SaveAs("QuizResult.xlsx");
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show("엑셀 저장 중 오류 발생: " + ex.Message);
            }
        }
    }
}