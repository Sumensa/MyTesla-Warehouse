using System;
using System.Collections.ObjectModel;
using Microsoft.Maui.Controls;

namespace Maui_L_M_System.Pages
{
    public partial class DataManagementPage : ContentPage
    {
        public ObservableCollection<DataRecord> DataRecords { get; set; }

        public DataManagementPage()
        {
            InitializeComponent();
            DataRecords = new ObservableCollection<DataRecord>();
            DataListView.ItemsSource = DataRecords;
            LoadSampleData();
            UpdateStatistics();
        }

        private void LoadSampleData()
        {
            // 添加示例数据
            DataRecords.Add(new DataRecord
            {
                Id = 1,
                Title = "温度读数",
                Description = "实验室A的温度监控数据",
                Value = 23.5,
                Unit = "°C",
                Timestamp = DateTime.Now.AddHours(-2)
            });

            DataRecords.Add(new DataRecord
            {
                Id = 2,
                Title = "湿度读数",
                Description = "实验室B的湿度监控数据",
                Value = 45.2,
                Unit = "%",
                Timestamp = DateTime.Now.AddHours(-1)
            });

            DataRecords.Add(new DataRecord
            {
                Id = 3,
                Title = "压力读数",
                Description = "实验设备的压力监控数据",
                Value = 101.3,
                Unit = "kPa",
                Timestamp = DateTime.Now
            });
        }

        private void UpdateStatistics()
        {
            TotalRecordsLabel.Text = $"总记录数: {DataRecords.Count}";
            
            int todayCount = 0;
            var today = DateTime.Today;
            foreach (var record in DataRecords)
            {
                if (record.Timestamp.Date == today)
                    todayCount++;
            }
            
            TodayRecordsLabel.Text = $"今日记录: {todayCount}";
        }

        private void OnRefreshClicked(object sender, EventArgs e)
        {
            // 实际应用中这里会从数据库或设备获取最新数据
            LoadSampleData();
            UpdateStatistics();
            DisplayAlert("提示", "数据已刷新", "确定");
        }

        private async void OnExportClicked(object sender, EventArgs e)
        {
            // 实际应用中这里会导出数据到文件
            await DisplayAlert("提示", "数据导出功能将在后续版本中实现", "确定");
        }

        private async void OnDeleteSelectedClicked(object sender, EventArgs e)
        {
            if (DataListView.SelectedItem == null)
            {
                await DisplayAlert("提示", "请先选择要删除的记录", "确定");
                return;
            }

            var selectedRecord = DataListView.SelectedItem as DataRecord;
            if (selectedRecord != null)
            {
                DataRecords.Remove(selectedRecord);
                UpdateStatistics();
            }
        }

        private async void OnViewDetailsClicked(object sender, EventArgs e)
        {
            var button = sender as Button;
            var record = button?.CommandParameter as DataRecord;

            if (record != null)
            {
                await DisplayAlert("数据详情", 
                    $"标题: {record.Title}\n" +
                    $"描述: {record.Description}\n" +
                    $"数值: {record.Value} {record.Unit}\n" +
                    $"时间: {record.Timestamp:yyyy-MM-dd HH:mm:ss}", 
                    "确定");
            }
        }
    }

    public class DataRecord
    {
        public int Id { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }
        public double Value { get; set; }
        public string Unit { get; set; }
        public DateTime Timestamp { get; set; }
    }
}