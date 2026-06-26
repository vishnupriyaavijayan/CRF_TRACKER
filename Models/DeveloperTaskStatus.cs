using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace CRF_TRACKER.Models
{
    public class DeveloperTaskStatus
    {
        public int UpdateId { get; set; }               
        public int DeveloperId { get; set; }            
        public int TaskId { get; set; }                 
        public string TaskDescription { get; set; }
        public string PauseDescription { get; set; }
        public string CompletedDescription { get; set; }
        public DateTime? StartDate { get; set; }        
        public DateTime? PauseDate { get; set; }        
        public DateTime? CompleteDate { get; set; }    
        public int Status { get; set; }

        public string WorkDescription { get; set; }

    }
    public class UpdatedDailyWorkVM
    {
        public int DailyId { get; set; }
        public string WorkDate { get; set; }
        public List<TaskVM> Tasks { get; set; }
    }

    public class TaskVM
    {
        public string TaskTitle { get; set; }
        public string TaskDescription { get; set; }
        public string StartTime { get; set; }
        public string EndTime { get; set; }
        public string Status { get; set; }
    }

}