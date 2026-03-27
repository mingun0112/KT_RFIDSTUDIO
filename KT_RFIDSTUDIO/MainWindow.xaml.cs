using nesslab.reader.api;
using System;
using System.ComponentModel;
using System.Text;
using System.Windows;

namespace KT_RFIDSTUDIO
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        // 리더객체 선언
        private Reader reader;

        public MainWindow()
        {
            InitializeComponent();
            InitializeReader();
        }

        private void InitializeReader()
        {
            // 리더객체를 TCP연결타입으로 생성
            reader = new Reader(ConnectType.Tcp);

            // 리더의 모델타입 설정
            reader.ModelType = ModelType.NL_RF1000;

            // 리더응답 처리를 위한 이벤트 핸들러 추가
            reader.ReaderEvent += new ReaderEventHandler(OnReaderEvent);

            // 연결 시도 (둘 중 하나만 사용해야 합니다. IP 버전을 남겨두었습니다.)
            // reader.ConnectSocket("192.168.10.91", Port.Viewer); 
            reader.ConnectSocket("192.168.72.102", 5578);
        }

        protected override void OnClosing(CancelEventArgs e)
        {
            if (reader != null)
            {
                // 리더 쓰레드가 동작중인가?
                // 그렇다면 먼저 리더 쓰레드를 종료해 준다.
                if (reader.IsHandling)
                {
                    System.Media.SystemSounds.Beep.Play(); // MessageBeep(0) 대체
                    e.Cancel = true;
                    reader.Close(CloseType.FormClose);
                }
                // 연결 시도중인가?
                // 연결 시도중일 때는 창닫기를 허용하지 않습니다
                // Thread's pool thread 가 결과를 통보할 대상이 필요합니다.
                else if (reader.IsConnecting)
                {
                    System.Media.SystemSounds.Beep.Play(); // MessageBeep(0) 대체
                    e.Cancel = true;
                }
                else
                {
                    base.OnClosing(e);
                }
            }
            else
            {
                base.OnClosing(e);
            }
        }

        private void OnReaderEvent(object sender, ReaderEventArgs e)
        {
            // WPF에서의 UI 스레드 접근 방식 (Dispatcher 사용)
            if (!Dispatcher.CheckAccess())
            {
                Dispatcher.BeginInvoke(new Action(() => OnReaderEvent(sender, e)));
                return;
            }

            switch (e.Kind)
            {
                case ReaderEventKind.Connected:
                    // 상태 메시지를 표시한다. (lblConnectStatus 텍스트블록이 있다고 가정)
                    // lblConnectStatus.Text = e.Message; 
                    Console.WriteLine("Connected: " + e.Message);

                    // 연결 성공 후 태그 읽기 시작 (옵션)
                    // reader.ReadTagId(TagType.ISO18000_6C_GEN2, ReadType.Multi);
                    break;

                case ReaderEventKind.Disconnected:
                case ReaderEventKind.timeout:
                    // 상태 메시지를 표시한다.
                    // lblConnectStatus.Text = e.Message;
                    Console.WriteLine("Disconnected/Timeout: " + e.Message);

                    // 창닫기를 통해서 발생되었으면 창을 닫아 준다.
                    if (e.CloseType == CloseType.FormClose) this.Close();
                    break;

                case ReaderEventKind.TagId:
                case ReaderEventKind.Buzzer:
                case ReaderEventKind.ContinueMode:
                case ReaderEventKind.QValue:
                case ReaderEventKind.Power:
                case ReaderEventKind.Session:
                case ReaderEventKind.AntennaState:
                    // 리더로부터의 수신 데이타는 바이트 배열에 들어 있으며 문자열로 디코딩하여 사용합니다.
                    string text = Encoding.ASCII.GetString(e.Payload);

                    // 한개 이상의 수신 데이타가 들어 있을 수 있습니다. 분리하여 처리합니다.
                    string[] tagIds = text.Split(new string[] { "\r\n>" }, StringSplitOptions.RemoveEmptyEntries);

                    foreach (string tagId in tagIds)
                    {
                        // 리스트박스에 추가 (lbxDetails 리스트박스가 있다고 가정)
                        // lbxDetails.Items.Insert(0, tagId);
                        Console.WriteLine("Received: " + tagId);
                    }
                    break;

                case ReaderEventKind.GetTagMemory:
                    // lbxDetails.Items.Insert(0, Encoding.ASCII.GetString(e.Payload));
                    Console.WriteLine("GetTagMemory: " + Encoding.ASCII.GetString(e.Payload));
                    break;

                case ReaderEventKind.SetTagMemory:
                    // lbxDetails.Items.Insert(0, Encoding.ASCII.GetString(e.Payload));
                    Console.WriteLine("SetTagMemory: " + Encoding.ASCII.GetString(e.Payload));
                    break;
            }
        }

        // 버튼 클릭 이벤트 등에서 호출할 수 있도록 분리
        private void StartInventory()
        {
            if (reader != null && reader.IsHandling)
            {
                reader.ReadTagId(TagType.ISO18000_6C_GEN2, ReadType.Multi);
            }
        }

        private void StopInventory()
        {
            if (reader != null && reader.IsHandling)
            {
                reader.StopOperation();
            }
        }
    }
}