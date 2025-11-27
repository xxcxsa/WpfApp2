using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;

namespace WpfApp2
{
    public partial class MainWindow : Window
    {
        Process? notepad;
        CancellationTokenSource cts = new();

        int counter = 0;
        object locker = new();

        SemaphoreSlim semaphore = new(3);

        public MainWindow() => InitializeComponent();

        // ======= 1) Process Exited =======
        private void StartNotepad_Click(object sender, RoutedEventArgs e)
        {
            notepad = new Process();
            notepad.StartInfo.FileName = "notepad.exe";
            notepad.EnableRaisingEvents = true;
            notepad.Exited += (s, a) =>
            Dispatcher.Invoke(()=> notepadStatus.Text="Notepad Закрыт");

            notepad.Start();
            notepadStatus.Text = "Запущен Notepad...";
        }

        // ======= 2) Background file load =======
        private async void LoadFile_Click(object sender, RoutedEventArgs e)
        {
            cts = new();
            fileStatus.Text = "Загрузка...";
            progressBar.Value = 0;

            await Task.Run(async () =>
            {
                for(int i=0;i<=100;i++)
                {
                    if (cts.IsCancellationRequested) return;
                    Dispatcher.Invoke(()=>progressBar.Value=i);
                    await Task.Delay(50);
                }
                Dispatcher.Invoke(()=> fileStatus.Text="Файл загружен ✓");
            });
        }

        private void StopLoad_Click(object sender, RoutedEventArgs e)
        {
            cts.Cancel();
            fileStatus.Text = "Остановка загрузки";
        }

        // ======= 3) lock threads =======
        private async void StartCounter_Click(object sender, RoutedEventArgs e)
        {
            counter=0;
            Task t1 = Task.Run(()=> Increment());
            Task t2 = Task.Run(()=> Increment());
            await Task.WhenAll(t1,t2);
            counterResult.Text = $"Итог счётчика: {counter}";
        }

        void Increment()
        {
            for(int i=0;i<50000;i++)
                lock(locker) counter++;
        }

        // ======= 4) SemaphoreSlim =======
        private async void StartSemaphore_Click(object sender, RoutedEventArgs e)
        {
            semOutput.Text="";
            Task[] tasks=new Task[10];

            for(int i=0;i<10;i++)
            {
                int id=i;
                tasks[i]=Task.Run(async ()=>{
                    await semaphore.WaitAsync();
                    Dispatcher.Invoke(()=> semOutput.Text += $"Поток {id} вошел\n");
                    await Task.Delay(1000);
                    semaphore.Release();
                    Dispatcher.Invoke(()=> semOutput.Text += $"Поток {id} вышел\n");
                });
            }
            await Task.WhenAll(tasks);
            semOutput.Text += "\nВсе завершены!";
        }
    }
}
