using System.Windows;

namespace Diary
{
    public partial class MainWindow : Window
    {
        private readonly DiaryBlockchainService _diaryService = new();

        public MainWindow()
        {
            InitializeComponent();
        }

        private void EncryptButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var walletPrivateKey = WalletPrivateKeyBox.Password.Trim();
                var diaryText = DiaryInputTextBox.Text.Trim();

                var cipherText = _diaryService.EncryptDiary(walletPrivateKey, diaryText);
                EncryptedPreviewTextBox.Text = cipherText;
                ReadCipherTextBox.Text = cipherText;
                SetStatus("状态：日记已加密，可以写入区块链。");
            }
            catch (Exception ex)
            {
                SetStatus($"状态：加密失败。{ex.Message}");
                MessageBox.Show(ex.Message, "加密失败", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async void WriteToChainButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var walletPrivateKey = WalletPrivateKeyBox.Password.Trim();
                var diaryText = DiaryInputTextBox.Text.Trim();
                var cipherText = string.IsNullOrWhiteSpace(EncryptedPreviewTextBox.Text)
                    ? _diaryService.EncryptDiary(walletPrivateKey, diaryText)
                    : EncryptedPreviewTextBox.Text.Trim();

                ToggleBusyState(true);
                SetStatus("状态：正在把加密日记写入 BSV TestNet...");

                var txId = await Task.Run(() => _diaryService.WriteEncryptedDiaryToBlockchain(walletPrivateKey, cipherText));

                EncryptedPreviewTextBox.Text = cipherText;
                WriteResultTextBox.Text = txId;
                TxIdInputTextBox.Text = txId;
                SetStatus($"状态：写入成功。TxId: {txId}");
            }
            catch (Exception ex)
            {
                SetStatus($"状态：写入失败。{ex.Message}");
                MessageBox.Show(ex.Message, "写入失败", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                ToggleBusyState(false);
            }
        }

        private async void ReadFromChainButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var txId = TxIdInputTextBox.Text.Trim();

                ToggleBusyState(true);
                SetStatus("状态：正在从 BSV TestNet 读取链上密文...");

                var cipherText = await Task.Run(() => _diaryService.ReadEncryptedDiaryFromBlockchain(txId));

                ReadCipherTextBox.Text = cipherText;
                SetStatus("状态：已读取链上密文，可以继续解密。");
            }
            catch (Exception ex)
            {
                SetStatus($"状态：读取失败。{ex.Message}");
                MessageBox.Show(ex.Message, "读取失败", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                ToggleBusyState(false);
            }
        }

        private void DecryptButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var walletPrivateKey = WalletPrivateKeyBox.Password.Trim();
                var cipherText = ReadCipherTextBox.Text.Trim();

                var diaryText = _diaryService.DecryptDiary(walletPrivateKey, cipherText);
                DecryptedDiaryTextBox.Text = diaryText;
                SetStatus("状态：解密成功，已显示日记内容。");
            }
            catch (Exception ex)
            {
                SetStatus($"状态：解密失败。{ex.Message}");
                MessageBox.Show(ex.Message, "解密失败", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ToggleBusyState(bool isBusy)
        {
            EncryptButton.IsEnabled = !isBusy;
            WriteToChainButton.IsEnabled = !isBusy;
            ReadFromChainButton.IsEnabled = !isBusy;
            DecryptButton.IsEnabled = !isBusy;
        }

        private void SetStatus(string message)
        {
            StatusTextBlock.Text = message;
        }
    }
}
