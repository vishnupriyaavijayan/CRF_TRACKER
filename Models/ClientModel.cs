using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Web;
using System.Web.Mvc;


namespace CRF_TRACKER.Models
{
    public class ClientModel
    {


    }
    public class department
    {
        public string dep_name { get; set; }
        public int dep_id { get; set; }


    }
    public class ModifyReturnedCRFModel
    {
        public int Module_Id { get; set; }

        public string ModuleName { get; set; }
        public string DepartmentName { get; set; }
        public string RequirementDesc { get; set; }
        public string Priority { get; set; }
        public DateTime? ExpectedDate { get; set; }

        // Existing file
        public string FilePath { get; set; }

        // New file (optional)
        public HttpPostedFileBase UploadedFile { get; set; }

        // Return remark
        public string ReturnRemark { get; set; }

        public bool HasFile { get; set; }
    }




    public class ProductionDisplay
    {
        public int Prod_ID { get; set; }
        public int UAT_ID { get; set; }
        public int Module_ID { get; set; }
        public string Module_Title { get; set; }
        public string Module_Name { get; set; }
        public string Product_Descr { get; set; }
        public int Prod_Status { get; set; }
        public DateTime? Prod_Date { get; set; }
        public DateTime? UAT_Sent_Date { get; set; }
        public DateTime? Client_UAT_Date { get; set; }
        public int UAT_Status { get; set; }
        public int? Status { get; set; }
    }

    public class ReleasedModuleDetails
    {
        public int ProdId { get; set; }
        public int UatId { get; set; }
        public int ModuleId { get; set; }
        public string ModuleTitle { get; set; }
        public string ModuleName { get; set; }
        public string ProductDescr { get; set; }
        public string ProdStatus { get; set; }
        public DateTime? ProdDate { get; set; }
        public DateTime? UatSentDate { get; set; }
        public DateTime? ReleaseSentDate { get; set; }
        public DateTime? ClientUatDate { get; set; }
        public string UATStatus { get; set; }
        public string MasterStatus { get; set; }
        public DateTime? ReleaseVerificationDate { get; set; }

    }



    public class DeveloperAssign
    {
        public string Value { get; set; }
        public string Text { get; set; }
    }

    public class SaveBRSModel
    {

        public string ModuleType { get; set; }


        public string ModuleName { get; set; }


        public int DepartmentId { get; set; }

        public string requirement { get; set; }


        public string Priority { get; set; }



        public DateTime ExpectedDate { get; set; }

        // For file upload (used in the form)

        public HttpPostedFileBase SupportingFile { get; set; }

        // These will be set in the controller, not from the form
        public string SubmittedBy { get; set; }

        public DateTime SubmittedDate { get; set; }

        public string Status { get; set; }
        public string CRFTitle { get; set; }
    }

    public class BRSViewModel
    {
       
        public int Module_Id { get; set; }
        public string ModuleType { get; set; }
        public string ModuleName { get; set; }
        public int DepartmentId { get; set; }
        public string RequirementDesc { get; set; }
        public string Priority { get; set; }
        public DateTime? ExpectedDate { get; set; }
        public int SubmittedBy { get; set; }
        public string SubmittedBy_Name { get; set; }
        public DateTime SubmittedDate { get; set; }
        public int Status { get; set; }        // int
        public string module_title { get; set; }
        public string RequestedByDepartment { get; set; }
        public string AssignedByName { get; set; }
        public string DeveloperName { get; set; }
        


        // File info
        public string FilePath { get; set; }
        public string FileType { get; set; }
        public DateTime? FileUploadedDate { get; set; }
        public byte[] FileData { get; set; }
        public List<BRSFile> Files { get; set; } = new List<BRSFile>();
        public int BHId { get; set; }
        public string BHRemarks { get; set; }
        public DateTime? BHRecomDate { get; set; }
        public int Coord_Id { get; set; }
        public string Coord_Remarks { get; set; }
        public DateTime? CoorRecomDate { get; set; }
        public int Tech_Id { get; set; }
        public string Tech_Remarks { get; set; }
        public DateTime? TechRecomDate { get; set; }
        public DateTime? TargetDate { get; set; }
        public string ManHours { get; set; }
        public int Cfo_Id { get; set; }
        public string Cfo_Remarks { get; set; }
        public DateTime? CfoApprovDate { get; set; }
        public int Ceo_Id { get; set; }
        public string Ceo_Remarks { get; set; }
        public DateTime? CeoApprovDate { get; set; }
        public string BH_Name { get; set; }
        public string Coord_Name { get; set; }
        public string Tech_Name { get; set; }
        public string CFO_Name { get; set; }
        public string CEO_Name { get; set; }

        public int crf_id { get; set; }
        public string CRF_ID { get; set; }

        public string Module_Title { get; set; }
        public string ASS_CRF_TITLE { get; set; }
        public DateTime? DEV_START { get; set; }
        public DateTime? DEV_END { get; set; }
        public DateTime? QA_START { get; set; }
        public DateTime? QA_END { get; set; }
        public DateTime? TARGET_DATE { get; set; }
        public string MAN_HOURS { get; set; }
        public string DEVELOPER { get; set; }
        public string DESCRIPTION { get; set; }
        public string ENTERED_BY { get; set; }
        public DateTime? ENTERED_DATE { get; set; }
        public int crf_status { get; set; }
        public string DEVELOPER_NAME { get; set; }
        public string ENTERED_BY_NAME { get; set; }
        public string ReturnRemark { get; set; }
        public string SubmittedByName { get; set; }
    
        public string StatusText { get; set; } // string  ✅ you already have this!

        public DateTime? DevStartDate { get; set; }
        public DateTime? DevEndDate { get; set; }




    }
    public class BRSFile
    {
        public string FilePath { get; set; }
        public string FileType { get; set; }
        public DateTime? FileUploadedDate { get; set; }
    }

    public class PendingTaskInfo
    {
        public string EMP_NAME { get; set; }
        public int TASK_ID { get; set; }
        public string TASK_TITLE { get; set; }
    }

    public class SelectBrsTitle
    {
        public string Text { get; set; }
        public string Value { get; set; }
        public int PostId { get; set; }
        public string Department { get; set; }
    }

    public class CRFCreationModel
    {
        public string CRF_ID { get; set; }
        public string CRF_TITLE { get; set; }
        public DateTime DEV_START { get; set; }
        public DateTime DEV_END { get; set; }
        public DateTime QA_START { get; set; }
        public DateTime QA_END { get; set; }
        public DateTime TARGET_DATE { get; set; }
        public string MAN_HOURS { get; set; }
        public string DEVELOPER { get; set; }
        public string DESCRIPTION { get; set; }
    }

    public class CRFViewModel
    {
        public string module_id { get; set; }
        public string module_title { get; set; }
        public string ASS_CRF_TITLE { get; set; }
        public DateTime? DEV_START { get; set; }
        public DateTime? DEV_END { get; set; }
        public DateTime? QA_START { get; set; }
        public DateTime? QA_END { get; set; }
        public DateTime? TARGET_DATE { get; set; }
        public string MAN_HOURS { get; set; }
        public string DEVELOPER { get; set; }
        public string DESCRIPTION { get; set; }

        public List<TaskViewModel> Tasks { get; set; } // sub-tasks
        public string STATUS { get; set; }
    }

    public class AssignCRF
    {
        public string crf_id { get; set; }
        public string CRF_ID { get; set; }
        
        public string module_id { get; set; }
        public string Module_Title { get; set; }
        public string ASS_CRF_TITLE { get; set; }
        public int TASK_ID { get; set; }
        public string TASK_TITLE { get; set; }
        public DateTime? START_DATE { get; set; }
        public DateTime? END_DATE { get; set; }
        public string TASK_MANHOURS { get; set; }
        public string TASK_DESCRIPTION { get; set; }
        public string ASSIGNED_BY { get; set; }
        public string TASK_STATUS { get; set; }
        public DateTime? ASSIGN_DATE { get; set; }
        public string DEVELOPER_NAME { get; set; }
        public int STATUS { get; set; }
        public int CRF_STATUS { get; set; }
        public int? DeveloperStatus { get; set; }
        public DateTime? DEVSTART_DATE { get; set; }
        public string DEVSTARTER_NAME { get; set; }
        public string START_DESCR { get; set; }
        public DateTime? DEVPAUSE_DATE { get; set; }
        public string DEVPAUSE_NAME { get; set; }
        public string PAUSE_DESCR { get; set; }
        public DateTime? DEVCOMPLETE_DATE { get; set; }
        public string DEVCOMPLETE_NAME { get; set; }
        public string COMPLETE_DESCR { get; set; }
        public string ASSIGNED_BY_NAME { get; set; }
        public DateTime? EXPE_QASTART { get; set; }
        public DateTime? EXPE_QAEND { get; set; }
        public DateTime? MOD_TARGETDATE { get; set; }
        public List<SelectBrsTitle> DeveloperList { get; set; }
        public string REMARK { get; set; }
        public string TEST_SUMMARY_PATH { get; set; }
        public string FILE_PATH { get; set; }
        public DateTime? SubmittedDate { get; set; }
        public string DEVELOPER { get; set; }


    }

    public class TaskViewModel
    {
        public string CRF_ID { get; set; }
        public string CRF_TITLE { get; set; }
        public string ASS_CRF_TITLE { get; set; }
        public DateTime? DEV_START { get; set; }
        public DateTime? DEV_END { get; set; }
        public DateTime? QA_START { get; set; }
        public DateTime? QA_END { get; set; }
        public DateTime? TARGET_DATE { get; set; }
        public string MAN_HOURS { get; set; }
        public string DEVELOPER { get; set; }
        public string DESCRIPTION { get; set; }
    }

    public class CRFAssignPayload
    {
        public string crf_id { get; set; }
        public int module_id { get; set; }
        public List<CRFTaskDetail> Tasks { get; set; }
        public List<TestSummaryDetail> TestSummaries { get; set; }
    }

    public class TestSummaryDetail
    {
        public string TestCase { get; set; }
        public string ExpectedResult { get; set; }
        public int ModuleId { get; set; }
    }

    public class CRFTaskDetail
    {
        public string Crf_Assign_Id { get; set; }
        public string TASK_TITLE { get; set; }
        public string TASK_DESCRIPTION { get; set; }
        public DateTime? START_DATE { get; set; }
        public DateTime? END_DATE { get; set; }
        public string TASK_MANHOURS { get; set; }
        public string CRF_ID { get; set; } // Optional, if you're storing per-task CRF_ID
    }
    public class CRFProgressModel
    {
        public int module_id { get; set; }
        public string Module_Title { get; set; }
        public string ModuleType { get; set; }
        public string ModuleName { get; set; }
        public int Status { get; set; }
        public string Status_Label { get; set; }
        public int Current_Step { get; set; }
        public string Color_Code { get; set; }

        public DateTime? Submitted_Date { get; set; }
        public DateTime? BH_Recom_Date { get; set; }
        public DateTime? Coor_Recom_Date { get; set; }
        public DateTime? Tech_Recom_Date { get; set; }

        public DateTime? CFO_Approve_Date { get; set; }
        public DateTime? CEO_Approve_Date { get; set; }
        public DateTime? CRF_Created_Date { get; set; }
        public DateTime? Assign_Date { get; set; }
        public DateTime? Start_Date { get; set; }
        public DateTime? Pause_Date { get; set; }
        public DateTime? Complete_Date { get; set; }
        public DateTime? CRF_Verified_Date { get; set; }
        public DateTime? QA_Start_Date { get; set; }
        public DateTime? QA_End_Date { get; set; }
        public DateTime? QA_Verified_Date { get; set; }
        public string Requirement_Desc { get; set; }
        public int? Submitted_By_Code { get; set; }
        public string Submitted_By_Name { get; set; }
        public int? BH_ID { get; set; }
        public string BH_Name { get; set; }
        public int? COOR_ID { get; set; }
        public string COOR_Name { get; set; }
        public int? TECH_ID { get; set; }
        public string TECH_Name { get; set; }
        public int? CFO_ID { get; set; }
        public string CFO_Name { get; set; }
        public int? CEO_ID { get; set; }
        public string CEO_Name { get; set; }
        public DateTime? UAT_Sent_Date { get; set; }
        public DateTime? Client_UAT_Date { get; set; }
        public DateTime? Prod_Date { get; set; }
        public string UAT_Status { get; set; }
        public string Prod_Status { get; set; }

        public DateTime? Release_Sent_Date { get; set; }
        public DateTime? Release_Ver_Date { get; set; }
        public DateTime? CRF_Close_Date { get; set; }



        public List<ProgressStep> Steps
        {
            get
            {
                var steps = new List<ProgressStep>();

                switch (Status)
                {
                    case 1: // Requested
                        steps.Add(new ProgressStep { Label = "CRF Requested", Tooltip = "CRF Created", Color = "light" });
                        break;

                    case 2: // BH Recommended
                        steps.Add(new ProgressStep { Label = "CRF Requested", Tooltip = "CRF Created", Color = "success" });
                        steps.Add(new ProgressStep { Label = "BH Recommended", Tooltip = "Recommended by BH", Color = "success" });
                        break;

                    case 3: // Coordinator Recommended
                        steps.Add(new ProgressStep { Label = "CRF Requested", Tooltip = "CRF Created", Color = "success" });
                        steps.Add(new ProgressStep { Label = "BH Recommended", Tooltip = "Recommended by BH", Color = "success" });
                        steps.Add(new ProgressStep { Label = "Coordinator Recommended", Tooltip = "Recommended by Coordinator", Color = "success" });
                        break;

                    case 8: // BH Rejected
                        steps.Add(new ProgressStep { Label = "CRF Requested", Tooltip = "CRF Created", Color = "success" });
                        steps.Add(new ProgressStep { Label = "BH Rejected", Tooltip = "Rejected by BH", Color = "danger" });
                        break;

                    case 9: // Coordinator Returned
                        steps.Add(new ProgressStep { Label = "CRF Requested", Tooltip = "CRF Created", Color = "success" });
                        steps.Add(new ProgressStep { Label = "BH Recommended", Tooltip = "Recommended by BH", Color = "success" });
                        steps.Add(new ProgressStep { Label = "Returned", Tooltip = "Returned by Coordinator", Color = "warning" });
                        break;
                }

                return steps;
            }
        }
    }

    public class ProgressStep
    {
        public string Label { get; set; }
        public string Tooltip { get; set; }
        public string Color { get; set; }
    }
    public class CRFProgressViewModel
    {
        public int module_id { get; set; }
        public string module_title { get; set; }
        public string ModuleType { get; set; }
        public string ModuleName { get; set; }
        public int Status { get; set; }
        public int CurrentStep { get; set; }
        public string Status_Label { get; set; }
        public int Current_Step { get; set; }
        public string Color_Code { get; set; }
        public DateTime SubmittedDate { get; set; }
    }

    public class QADetailDto
    {
        public int Module_Id { get; set; }
        public string ModuleType { get; set; }
        public string ModuleName { get; set; }
        public string Module_Title { get; set; }
        public string SubmittedBy { get; set; }
        public DateTime SubmittedDate { get; set; }
        public int CRF_ID { get; set; }
        public int? Task_ID { get; set; }
        public string QA_Assign_To { get; set; }
        public DateTime QA_StartDate { get; set; }
        public DateTime QA_EndDate { get; set; }
        public DateTime QA_Assigned_Date { get; set; }
        public string QA_Assigned_By { get; set; }
        public int QA_Assigned_By_Id { get; set; }
        public string QA_Description { get; set; }
        public string QA_Remarks { get; set; }
        public string QA_Status { get; set; }
        public DateTime Dev_QAStart { get; set; }
        public DateTime Dev_QACompl { get; set; }
        public string QA_Completion_Description { get; set; }
        public string QA_Result { get; set; }
        public string QA_Bug_result { get; set; }

        // New fields from MAAF_INT_CRF_TESTSUMMARY
        public string TEST_CASE { get; set; }
        public string EXPECTED_RESULT { get; set; }

        public List<string> TestScope { get; set; }  // Multiple checkbox values
        public string TestEnvironment { get; set; }
        public string ActualResult { get; set; }
        public int Total { get; set; }
        public int Pass { get; set; }
        public int Fail { get; set; }
        public int NotExecuted { get; set; }
        public int Iteration { get; set; }

        public int TASK_ID { get; set; }
        public string TASK_TITLE { get; set; }
        public string TASK_DESCRIPTION { get; set; }
        public DateTime Dev_Start { get; set; }
        public DateTime Dev_End { get; set; }
        public string Developer { get; set; }
        public string TASK_STATUS { get; set; }
        public DateTime? DEVSTART_DATE { get; set; }  // Nullable if can be missing
        public string ASS_CRF_TITLE { get; set; }
        public DateTime? ASSIGN_DATE { get; set; }
        public List<TestCaseDto> TestCases { get; set; } = new List<TestCaseDto>();
        public string Module_Name { get; set; }
        public string CRF_Name { get; set; }
    }

    public class VerifyCRFRequest
    {
        public int ModuleId { get; set; }
        public List<QADetailDto> QaDetails { get; set; }
    }

    public class VerifyModuleCRFViewModel
    {
        public int ModuleId { get; set; }
        public List<QADetailDto> QaDetails { get; set; }
    }


    public class TestCaseDto
    {
        public string TestCase { get; set; }
        public string ExpectedResult { get; set; }
        public string ActualResult { get; set; }
        public string TestCaseResult { get; set; }
    }


    public class CRFTestInformationViewModel
    {
        public int ModuleId { get; set; }
        public int CrfId { get; set; }

        public List<string> TestScope { get; set; }
        public string TestEnvironment { get; set; }

        public int Total { get; set; }
        public int Pass { get; set; }
        public int Fail { get; set; }
        public int NotExecuted { get; set; }
        public int Iteration { get; set; }

        // For display only:
        public string QA_Assign_To { get; set; }
        public string QA_Assigned_By { get; set; }
        public DateTime QA_Assigned_Date { get; set; }
        public string QA_Result { get; set; }
        public string QA_Bug_result { get; set; }
        public string QA_Completion_Description { get; set; }
        public string TEST_CASE { get; set; }
        public string EXPECTED_RESULT { get; set; }
        public string Dev_QAStart { get; set; }
        public string Dev_QACompl { get; set; }
    }

    public class ViewTestSummaryModel
    {
        // Main Test Summary
        public int InformationId { get; set; }
        public int ModuleId { get; set; }
        public string ModuleName { get; set; }
        public int CrfId { get; set; }
        public string CrfTitle { get; set; }
        public string TestScope { get; set; }
        public string TestEnvironment { get; set; }
        public string ActualResult { get; set; }

        public int Total { get; set; }
        public int Pass { get; set; }
        public int Fail { get; set; }
        public int NotExecuted { get; set; }

        public int Iteration { get; set; }

        // Checklist & Prerequisite - single items (as per your query)
        public int? ChecklistId { get; set; }
        public string ChecklistStatus { get; set; }

        public int? PrerequisiteId { get; set; }
        public int? PrerequisiteStatus { get; set; }

        // QA Assignment Info
        public DateTime? QA_StartDate { get; set; }
        public DateTime? QA_EndDate { get; set; }

        public int? QA_Assign_To { get; set; }
        public string QA_Assign_To_Name { get; set; }

        public DateTime? QA_AssignedDate { get; set; }

        public int? QA_Assign_By { get; set; }
        public string QA_Assign_By_Name { get; set; }

        public string QA_Description { get; set; }
        public string QA_Remarks { get; set; }

        // Dev QA Execution Info
        public DateTime? Dev_QAStart { get; set; }
        public DateTime? Dev_QACompl { get; set; }

        public string QA_CompletedDescription { get; set; }
        public string QA_Result { get; set; }
        public string QA_Bug_Result { get; set; }
        public string QA_Status { get; set; }

        public List<PrerequisiteModel> Prerequisites { get; set; }
        public List<ChecklistCoverageModel> ChecklistCoverages { get; set; }
        public List<TestCaseModel> TestCases { get; set; }

    }

    public class TestCaseDetail
    {
        public string TestCase { get; set; }
        public string ExpectedResult { get; set; }
        public string ActualResult { get; set; } // For textarea binding
        public string TestCaseResult { get; set; }
    }

    public class PrerequisiteModel
    {
        public int PrerequisiteId { get; set; }
        public int Status { get; set; }
        public string PrerequisiteText { get; set; }
        // add other fields if needed
    }

    public class ChecklistCoverageModel
    {
        public int ChecklistId { get; set; }
        public string ChecklistArea { get; set; }
        public string Status { get; set; }
        public string ChecklistPoints { get; set; }
        // add other fields if needed
    }

    public class TestCaseModel
    {
        public string TestCase { get; set; }
        public string ExpectedResult { get; set; }
        public string ActualResult { get; set; }
        public string TestCaseResult { get; set; }
    }

    public class DevDailyWork
    {
        public int ID { get; set; }
        public string TaskID { get; set; }
        public DateTime WorkDate { get; set; }
        public string ProjectName { get; set; }
        public string TechLeadName { get; set; }
        public string DeveloperName { get; set; }
        public List<DevDailyWorkTask> Tasks { get; set; } = new List<DevDailyWorkTask>();
    }

    public class DevDailyWorkTask
    {
        public string TaskDescription { get; set; }
        public string Priority { get; set; }
        public string Status { get; set; }
        public string StartTime { get; set; }
        public string EndTime { get; set; }
        public string Challenges { get; set; }
        public string Comments { get; set; }
    }

    public class SelectCRFDailyWork
    {
        public string Value { get; set; }
        public string Text { get; set; }
    }

    public class TaskDetails
    {
        public string TaskId { get; set; }
        public string Title { get; set; }
        public string StartDate { get; set; }
        public string EndDate { get; set; }
        public string Description { get; set; }
        public string ManHours { get; set; }
        // New property for delay check
        public DateTime? RawEndDate { get; set; }

        public bool IsDelayed
        {
            get
            {
                return RawEndDate.HasValue && RawEndDate.Value.Date < DateTime.Now.Date;
            }
        }
    }

    public class CRFDailyWorkViewModel
    {
        public List<SelectCRFDailyWork> ModuleList { get; set; }
        public List<SelectCRFDailyWork> DelayedTasks { get; set; }
    }


    public class DevDailyWorkUpdates
    {
        public int CrfId { get; set; }

    public string DelayReason { get; set; }

    public string TaskDescription { get; set; }

        public List<DailyTaskEntry> Tasks { get; set; }
        public List<AdditionalTask> AdditionalTasks { get; set; }



        // Add these for daily work submission
        public DateTime? WorkDate { get; set; }
        public string TaskTitle { get; set; }
        public string Task_Description { get; set; }
        public string StartTime { get; set; }
        public string EndTime { get; set; }
        public string Status { get; set; }

    }

    public class DailyTaskEntry
    {
        public string TaskId { get; set; }
        public string StartTime { get; set; }  // Format: HH:mm
        public string EndTime { get; set; }    // Format: HH:mm
        public string Status { get; set; }     // Optional
        public DateTime? WorkDate { get; set; }   // Format: yyyy-MM-dd (date input)

        public int WorkId { get; set; }
        public string WorkName { get; set; }
        public string WorkDescription { get; set; }
    }

    public class DevTask
    {
        public string TaskId { get; set; }
        public string TaskDescription { get; set; }
        public string Status { get; set; }
        public string StartTime { get; set; } // HH:mm
        public string EndTime { get; set; }
        public string AdditionalTasks { get; set; }
        public string AdStartTime { get; set; }
        public string AdEndTime { get; set; }
        public string AdStatus { get; set; }
        public string AdComments { get; set; }
    }

    public class AdditionalTask
    {
        public string ADTaskTitle { get; set; }
        public string ADStartTime { get; set; }
        public string ADEndTime { get; set; }
        public string ADStatus { get; set; }
        public string ADComments { get; set; }
    }

    public class FailedQAModalViewModel
    {
        public int Module_Id { get; set; }
        public int CRF_ID { get; set; }
        public string QA_Assign_To { get; set; }
        public DateTime QA_StartDate { get; set; }
        public DateTime QA_EndDate { get; set; }
        public DateTime QA_Assigned_Date { get; set; }
        public string QA_Assigned_By { get; set; }
        public string QA_Description { get; set; }
        public string QA_Remarks { get; set; }
        public string QA_Status { get; set; }
        public DateTime Dev_QAStart { get; set; }
        public DateTime Dev_QACompl { get; set; }
        public string QA_Completion_Description { get; set; }
        public string QA_Result { get; set; }
        public string QA_Bug_result { get; set; }

        // New fields from MAAF_INT_CRF_TESTSUMMARY
        public string TEST_CASE { get; set; }
        public string EXPECTED_RESULT { get; set; }

        public List<string> TestScope { get; set; }  // Multiple checkbox values
        public string TestEnvironment { get; set; }
        public string ActualResult { get; set; }
        public int Total { get; set; }
        public int Pass { get; set; }
        public int Fail { get; set; }
        public int NotExecuted { get; set; }
        public int Iteration { get; set; }
        public int FailCount { get; set; }
        public int TASK_ID { get; set; }

        public List<TestCaseDto> TestCases { get; set; } = new List<TestCaseDto>();

        public List<SelectBrsTitle> DeveloperList { get; set; }
    }
    public class TodoModel
    {
        public DateTime TODO_DATE { get; set; }
        public TimeSpan FROM_TIME { get; set; }
        public TimeSpan TO_TIME { get; set; }
        public string VENUE { get; set; }
        public string TODO_TITLE { get; set; }
        public string TODO_DESCR { get; set; }
        public string SENT_MAIL { get; set; }  // "Yes" or "No"
        public string MAIL_ID { get; set; }
        public string MAIL_CONTENT { get; set; }
    }

    public class CoordDailyWorkTask
    {
        public string WorkName { get; set; }
        public string Status { get; set; }
        public string StartTime { get; set; }   // comes as "HH:mm"
        public string EndTime { get; set; }     // comes as "HH:mm"
        public string WorkDescription { get; set; }
    }

    public class CoordDailyWorkForm
    {
        public DateTime WorkDate { get; set; }
        public List<CoordDailyWorkTask> Tasks { get; set; } = new List<CoordDailyWorkTask>();
    }
    public class TechDailyWorkForm
    {
        public DateTime WorkDate { get; set; }
        public List<TechDailyWorkTask> Tasks { get; set; } = new List<TechDailyWorkTask>();
    }

    public class TechDailyWorkTask
    {
        public string WorkName { get; set; }
        public string Status { get; set; }
        public string StartTime { get; set; }   // comes as "HH:mm"
        public string EndTime { get; set; }     // comes as "HH:mm"
        public string WorkDescription { get; set; }
    }

    public class TechDailyWorkItem
    {
        public int WorkId { get; set; }
        public DateTime WorkDate { get; set; }
        public string WorkName { get; set; }
        public string Status { get; set; }
        public string StartTime { get; set; }
        public string EndTime { get; set; }
        public string WorkDescription { get; set; }
    }

    public class CoordinatorDailyWorkItem
    {
        public int WorkId { get; set; }
        public DateTime WorkDate { get; set; }
        public string WorkName { get; set; }
        public string Status { get; set; }
        public string StartTime { get; set; }
        public string EndTime { get; set; }
        public string WorkDescription { get; set; }
    }

    public class DeveloperDailyWorkItem
    {
        public int WorkId { get; set; }
        public int CrfId { get; set; }
        public int TaskId { get; set; }
        public DateTime WorkDate { get; set; }
        public string WorkName { get; set; }
        public string StartTime { get; set; }
        public string EndTime { get; set; }
        public string DelayTaskTitle { get; set; }
        public string WorkDescription { get; set; }
        public string TaskTitle { get; set; }
        public string AssCrfTitle { get; set; }
        public string CrfTitle { get; set; }
    }

    public class DevDailyWorkRequest
    {
        public DateTime? DtOfReq { get; set; }            // Maps to dt_of_req (date of request)
        public string DtOfReqStr { get; set; }
        public string ReasonForReq { get; set; }         // Maps to reason_for_req (request description)
        public int EmpId { get; set; }                    // Maps to emp_id (employee id)
        public string EmpName { get; set; }
        public int Daily_Id { get; set; }
        public int StatusApprov { get; set; }
        public int UserId { get; set; }
        public int CrfId { get; set; }

    }

    public class DailyRequestApprovalViewModel
    {
        public List<DevDailyWorkRequest> Approved { get; set; }
        public List<DevDailyWorkRequest> Rejected { get; set; }
    }

    public class DailyWorkInsertModel
    {
        public DateTime WorkDate { get; set; }
        public string TaskTitle { get; set; }
        public string TaskDescription { get; set; }
        public string StartTime { get; set; }
        public string EndTime { get; set; }
        public string Status { get; set; }
    }

    public class DailyWorkModel
    {
        public int DailyId { get; set; }
        public DateTime WorkDate { get; set; }
        public string TaskTitle { get; set; }
        public string TaskDescription { get; set; }
        public string StartTime { get; set; }  // "HH:mm" format
        public string EndTime { get; set; }
        public string Status { get; set; }
    }

    public class CRFQASummaryViewModel
    {
        public int Module_Id { get; set; }
        public int CRF_ID { get; set; }
        public string CRF_Title { get; set; }
        public string QA_Result { get; set; }
        public string QA_Remarks { get; set; }
        public int Status { get; set; }
        public DateTime? QA_Verified_Date { get; set; }
    }


    public class UATInsertDto
    {
        public int UAT_ID { get; set; }
        public int MODULE_ID { get; set; }
        public int Module_id { get; set; }
        public string Modulename { get; set; }
        public string Module_Title { get; set; }
        public DateTime? Modreq_dt { get; set; }

        public int Developer { get; set; }
        public int UAT_Sent_To { get; set; }
        public string UAT_Default_Sent { get; set; }  // ✅ Correct type
        public int QA_Assigned_By_Id { get; set; }
        public string Project_Link { get; set; }
        public string Credentials { get; set; }
        public string UAT_Description { get; set; }
        public int UAT_Status { get; set; }
        public string UAT_CLIENT_REPORT { get; set; }
        public string UAT_CLIENT_DESCR { get; set; }

    }

    public class LoginSettingsViewModel
    {
        public int DepartmentId { get; set; }
        public int SubDepartmentId { get; set; }
        public int ReportToEmployeeId { get; set; } // Employee Code

        public List<LoginSetting> ExistingSettings { get; set; } // List for displaying data
    }


    public class LoginSetting
    {
        public int DeptId { get; set; }
        public string SubDept { get; set; }
        public string ReportTo { get; set; }
        public string AddedBy { get; set; }
        public DateTime AddedOn { get; set; }
        public string DeptName { get; set; }       // <-- new
    }



    public class ProductionInsertDto
    {
        public int UAT_ID { get; set; }
        public int Module_ID { get; set; }
        public string Prod_Description { get; set; }
    }

}