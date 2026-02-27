using System.Collections.ObjectModel;
using System.Media;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using System.Speech.Synthesis;
using System.Net.NetworkInformation; // 인터넷 체크용 추가

namespace EnglishQuizApp
{
    public partial class MainWindow : Window
    {
        // UI와 연동될 동적 리스트
        private ObservableCollection<string> userSentence = new();
        private ObservableCollection<string> wordBank = new();

        // 앞서 만든 클래스들 인스턴스화
        private QuizManager _quiz = new();
        private ExcelService _excel = new();

        // 1. MediaPlayer로 교체
        private MediaPlayer _correctSound = new MediaPlayer();
        private MediaPlayer _wrongSound = new MediaPlayer();
        private MediaPlayer player = new MediaPlayer();

        // 👈 음성 합성기 객체 생성
        private SpeechSynthesizer _reader = new SpeechSynthesizer();
        private void PrepareSounds()
        {
            try
            {
                // 1. 실행 파일이 있는 폴더의 절대 경로 확인
                string baseDir = AppDomain.CurrentDomain.BaseDirectory;

                // 2. 파일 경로 결합 (Sounds 폴더 안의 mp3 파일)
                string correctPath = System.IO.Path.Combine(baseDir, "Sounds", "correct.mp3");
                string wrongPath = System.IO.Path.Combine(baseDir, "Sounds", "wrong.mp3");

                // 3. 파일이 실제로 존재하는지 확인 (없으면 메시지 박스 띄움)
                if (!System.IO.File.Exists(correctPath))
                {
                    MessageBox.Show($"파일이 없습니다: {correctPath}");
                    return;
                }

                // 4. Uri를 통한 파일 오픈
                _correctSound.Open(new Uri(correctPath, UriKind.Absolute));
                _wrongSound.Open(new Uri(wrongPath, UriKind.Absolute));

                _correctSound.Volume = 1.0; // 볼륨 최대
                _wrongSound.Volume = 1.0;
            }
            catch (Exception ex)
            {
                MessageBox.Show("사운드 설정 오류: " + ex.Message);
            }
            _correctSound.Volume = 0; // 평소에는 무음
            _wrongSound.Volume = 0;
        }

        public MainWindow()
        {
            InitializeComponent();

            // UI 컨트롤에 리스트 연결
            ResultPanel.ItemsSource = userSentence;
            WordBankPanel.ItemsSource = wordBank;
            // TTS 설정 (속도 조절 가능: -10 ~ 10)
            _reader.Rate = 0;
            _reader.Volume = 50;
            PrepareSounds();
            LoadCurrentLevel();
        }

        private void BtnOpenFile_Click(object sender, RoutedEventArgs e)
        {
            // 1. 파일 선택 창 설정
            OpenFileDialog openFileDialog = new OpenFileDialog();
            openFileDialog.Filter = "Excel Files (*.xlsx)|*.xlsx|All files (*.*)|*.*";

            // 2. 사용자가 파일을 선택했을 때
            if (openFileDialog.ShowDialog() == true)
            {
                string selectedPath = openFileDialog.FileName;

                // 3. QuizManager에 경로 전달 및 데이터 로드
                if (_quiz.LoadFromExcel(selectedPath))
                {
                    TxtFileName.Text = System.IO.Path.GetFileName(selectedPath);
                    MessageBox.Show($"{_quiz.TotalSteps}개의 문장을 불러왔습니다.");
                    LoadCurrentLevel(); // 첫 번째 퀴즈 시작
                }
                else
                {
                    MessageBox.Show("불러올 수 있는 문장이 없습니다. 엑셀 형식을 확인하세요.");
                }
            }

        }
        private void ResultButton_Click(object sender, RoutedEventArgs e)
        {
            string word = (sender as Button).Content.ToString();
            wordBank.Add(word);
            userSentence.Remove(word);
        }
        private void LoadCurrentLevel()
        {
            if (!_quiz.IsLoaded) return;
            var step = _quiz.GetCurrentStep();
            userSentence.Clear();
            wordBank.Clear();
            foreach (var w in step.WordBank) wordBank.Add(w);

            TxtKorean.Text = step.Korean;
            TxtLevel.Text = $"Level {_quiz.CurrentLevel}/{_quiz.TotalSteps}";

            // 이미지 로드 (파일이 없을 경우 대비)
            try { ImgHint.Source = new BitmapImage(new Uri(System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, _quiz.GetImagePath()))); }
            catch { ImgHint.Source = null; }


        }

        private void WordButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn)
            {
                string word = btn.Content.ToString();
                userSentence.Add(word); // 조립 창으로 이동
                wordBank.Remove(word);  // 창고에서 제거
            }
        }

        private void CheckAnswer_Click(object sender, RoutedEventArgs e)
        {
            string result = string.Join(" ", userSentence).Replace(" .", ".");
            if (result == _quiz.GetCurrentStep().English)
            {
                //     _correctSound.Volume = 1.0; // 소리 켜기
                //   _correctSound.Stop(); _correctSound.Play();
                // 인터넷 연결 확인
                 if (NetworkInterface.GetIsNetworkAvailable())
                  {
                      // [온라인 모드] Google TTS 재생
                      string url = $"https://translate.google.com/translate_tts?ie=UTF-8&q={Uri.EscapeDataString(result)}&tl=en&client=tw-ob";
                      player.Stop();
                      player.Close();
                      player.Open(new Uri(url));
                      player.Play();
                  }
                  else
                  {
                    // [오프라인 모드] 윈도우 내장 음성으로 재생
                    // 2. 📢 완성된 문장 읽어주기 (시스템 오디오 사용)
                    _reader.SpeakAsyncCancelAll(); // 혹시 읽고 있다면 중단
                    _reader.SpeakAsync(result);     // 비동기로 읽기 (UI가 멈추지 않음)
                }
                if (_quiz.NextLevel()) {  LoadCurrentLevel(); }
                else { MessageBox.Show("모든 문제를 풀었습니다!"); }
            }
            else
            {
                _wrongSound.Volume = 1.0; // 소리 켜기
                _wrongSound.Stop(); _wrongSound.Play();
                MessageBox.Show("다시 시도해보세요.");
                // 결과창 초기화 및 단어 뱅크로 되돌리기
                ResetCurrentLevel();
            }
        }

        // 오답 시 현재 레벨의 단어 상태만 초기화하는 메서드
        private void ResetCurrentLevel()
        {
            var step = _quiz.GetCurrentStep();

            userSentence.Clear(); // 조립 창 비우기
            wordBank.Clear();    // 단어 선택창 비우기

            // 다시 섞인 단어들 채워넣기
            foreach (var word in step.WordBank)
            {
                wordBank.Add(word);
            }

        }
    }
}