using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;
using System.Web.SessionState;
using System.Web.UI.WebControls;
using System.Xml.Linq;
using CRF_TRACKER.App_Code;
using CRF_TRACKER.Attributes;
using CRF_TRACKER.Models;
using Dapper;
using Oracle.ManagedDataAccess.Client;
using Oracle.ManagedDataAccess.Types;

namespace CRF_TRACKER.Controllers
{
    
    [RoleAuthorize("Techlead")]
    public class TechleadController : Controller
    {
        // GET: Techlead

        static DataSet ds = null;
        OracleCommand com = new OracleCommand();

        public string conStr1;
        public string constr;
        OracleDataReader dr;
        //[HttpGet]
        //public ActionResult Techlead_Dashboard()
        //{
        //    MaafinDBHelper mdh = new MaafinDBHelper();
        //    mdh.Connection();
        //    string constr = mdh.conStr1;

        //    int crfCount = 0;
        //    int pendingCount = 0;
        //    int recommendedCount = 0;
        //    int rejectedCount = 0;   // Always 0 (no TL reject)
        //    int returnedCount = 0;

        //    using (OracleConnection con = new OracleConnection(constr))
        //    {
        //        con.Open();

        //        // Total CRFs
        //        using (OracleCommand cmd = new OracleCommand(
        //            "SELECT COUNT(*) FROM MAAF_INT_CRF_MASTERTBL", con))
        //        {
        //            crfCount = Convert.ToInt32(cmd.ExecuteScalar());
        //        }

        //        // Pending for Tech Lead (waiting for TL action)
        //        using (OracleCommand cmd = new OracleCommand(@"
        //    SELECT COUNT(*)
        //    FROM MAAF_INT_CRF_MASTERTBL
        //    WHERE Status = 3
        //", con))
        //        {
        //            pendingCount = Convert.ToInt32(cmd.ExecuteScalar());
        //        }

        //        // Recommended by Tech Lead
        //        using (OracleCommand cmd = new OracleCommand(@"
        //    SELECT COUNT(DISTINCT module_id)
        //    FROM MAAF_INT_CRF_MASTERTBL
        //    WHERE Status >= 4
        //      AND Status NOT IN (8,9,10,11,12,13,14)
        //", con))
        //        {
        //            recommendedCount = Convert.ToInt32(cmd.ExecuteScalar());
        //        }
        //        using (OracleCommand cmd = new OracleCommand(@"
        //                SELECT COUNT(*)
        //                FROM MAAF_INT_CRF_MASTERTBL
        //                WHERE Status IN (8, 11, 12)
        //            ", con))
        //        {
        //            rejectedCount = Convert.ToInt32(cmd.ExecuteScalar());
        //        }


        //        // Returned by Tech Lead
        //        using (OracleCommand cmd = new OracleCommand(@"
        //    SELECT COUNT(*)
        //    FROM MAAF_INT_CRF_MASTERTBL
        //    WHERE Status = 10
        //", con))
        //        {
        //            returnedCount = Convert.ToInt32(cmd.ExecuteScalar());
        //        }
        //    }

        //    ViewBag.CRFCount = crfCount;
        //    ViewBag.Techlead_PendingCount = pendingCount;
        //    ViewBag.Techlead_RecommendedCount = recommendedCount;
        //    ViewBag.Techlead_RejectedCount = rejectedCount; // always 0
        //    ViewBag.Techlead_ReturnedCount = returnedCount;

        //    return View();
        //}

        [HttpGet]
        public ActionResult Techlead_Dashboard()
        {
            MaafinDBHelper mdh = new MaafinDBHelper();
            mdh.Connection();
            string constr = mdh.conStr1;

            int crfCount = 0;
            int pendingCount = 0;
            int recommendedCount = 0;
            int rejectedCount = 0;
            int returnedCount = 0;

            // New dashboard box counts
            int verifyCrfCount = 0;
            int approveDateCount = 0;
            int verifyQaCount = 0;
            int verifyReleaseCount = 0;

            using (OracleConnection con = new OracleConnection(constr))
            {
                con.Open();

                // Total CRFs
                using (OracleCommand cmd = new OracleCommand(
                    "SELECT COUNT(*) FROM MAAF_INT_CRF_MASTERTBL", con))
                {
                    crfCount = Convert.ToInt32(cmd.ExecuteScalar());
                }

                // Pending for Tech Lead (waiting for TL action)
                using (OracleCommand cmd = new OracleCommand(@"
            SELECT COUNT(*)
            FROM MAAF_INT_CRF_MASTERTBL
            WHERE Status = 3
        ", con))
                {
                    pendingCount = Convert.ToInt32(cmd.ExecuteScalar());
                }

                // Recommended by Tech Lead
                using (OracleCommand cmd = new OracleCommand(@"
            SELECT COUNT(DISTINCT module_id)
            FROM MAAF_INT_CRF_MASTERTBL
            WHERE Status >= 4
              AND Status NOT IN (8,9,10,11,12,13,14)
        ", con))
                {
                    recommendedCount = Convert.ToInt32(cmd.ExecuteScalar());
                }

                // Rejected by Tech Lead
                using (OracleCommand cmd = new OracleCommand(@"
            SELECT COUNT(*)
            FROM MAAF_INT_CRF_MASTERTBL
            WHERE Status IN (8, 11, 12)
        ", con))
                {
                    rejectedCount = Convert.ToInt32(cmd.ExecuteScalar());
                }

                // Returned by Tech Lead
                using (OracleCommand cmd = new OracleCommand(@"
            SELECT COUNT(*)
            FROM MAAF_INT_CRF_MASTERTBL
            WHERE Status = 10
        ", con))
                {
                    returnedCount = Convert.ToInt32(cmd.ExecuteScalar());
                }

                // ============================
                // NEW DASHBOARD BOX COUNTS
                // ============================

                // Verify CRF
                using (OracleCommand cmd = new OracleCommand(@"
            SELECT COUNT(*)
            FROM MAAF_INT_CRF_MASTERTBL
            WHERE Status = 20
        ", con))
                {
                    verifyCrfCount = Convert.ToInt32(cmd.ExecuteScalar());
                }

                // Approve Date
                using (OracleCommand cmd = new OracleCommand(@"
            SELECT COUNT(*)
            FROM MAAF_INT_CRF_DEVDAILYWORK
            WHERE status_approv = 1
        ", con))
                {
                    approveDateCount = Convert.ToInt32(cmd.ExecuteScalar());
                }
                // Verify QA
                            using (OracleCommand cmd = new OracleCommand(@"
                SELECT COUNT(*)
                FROM MASSET.MAAF_INT_CRF_MASTERTBL m
                LEFT JOIN MASSET.MAAF_INT_CRF_QADETAILS q
                    ON m.MODULE_ID = q.MODULE_ID
                WHERE m.STATUS = 25 AND q.STATUS = 3
            ", con))
                            {
                    verifyQaCount = Convert.ToInt32(cmd.ExecuteScalar());
                }

                // Verify Release
                using (OracleCommand cmd = new OracleCommand(@"
            SELECT COUNT(*)
            FROM MAAF_INT_CRF_MASTERTBL
            WHERE Status = 30
        ", con))
                {
                    verifyReleaseCount = Convert.ToInt32(cmd.ExecuteScalar());
                }
            }

            // Existing cards
            ViewBag.CRFCount = crfCount;
            ViewBag.Techlead_PendingCount = pendingCount;
            ViewBag.Techlead_RecommendedCount = recommendedCount;
            ViewBag.Techlead_RejectedCount = rejectedCount;
            ViewBag.Techlead_ReturnedCount = returnedCount;

            // New boxes
            ViewBag.VerifyCRFCount = verifyCrfCount;
            ViewBag.ApproveDateCount = approveDateCount;
            ViewBag.VerifyQACount = verifyQaCount;
            ViewBag.VerifyReleaseCount = verifyReleaseCount;

            return View();
        }



        [HttpGet]
        public ActionResult TechleadCRF(int? status = null)
        {
            MaafinDBHelper mdh = new MaafinDBHelper();
            mdh.Connection();
            string constr = mdh.conStr1;

            List<BRSViewModel> brsList = new List<BRSViewModel>();
            string query = "";
            string viewName = "TechleadCRF";

            using (OracleConnection con = new OracleConnection(constr))
            {
                con.Open();
                using (var cmd = con.CreateCommand())
                {
                    // 🔹 PENDING – Waiting for Tech Lead
                    if (status == 5)
                    {
                        query = @"
                SELECT 
                    m.module_id, m.ModuleType, m.ModuleName, m.department_id, m.RequirementDesc,
                    m.Priority, m.ExpectedDate, m.SubmittedBy, m.SubmittedDate, m.Status, m.module_title,
                    f.FilePath, f.file_type, f.UploadedDate, f.file_data
                FROM MAAF_INT_CRF_MASTERTBL m
                LEFT JOIN Maaf_int_CRF_Module_Files f 
                       ON m.module_id = f.module_id
                WHERE m.Status = 3
                ORDER BY m.SubmittedDate DESC";

                        viewName = "PendingView";
                    }

                    // 🔹 RECOMMENDED – Recommended by Tech Lead
                    else if (status == 6)
                    {
                        query = @"
                SELECT *
                FROM (
                    SELECT 
                        m.module_id, m.ModuleType, m.ModuleName, m.department_id, m.RequirementDesc,
                        m.Priority, m.ExpectedDate, m.SubmittedBy, m.SubmittedDate, m.Status, m.module_title,
                        f.FilePath, f.file_type, f.UploadedDate, f.file_data,
                        ROW_NUMBER() OVER (
                            PARTITION BY m.module_id
                            ORDER BY f.UploadedDate DESC
                        ) rn
                    FROM MAAF_INT_CRF_MASTERTBL m
                    LEFT JOIN Maaf_int_CRF_Module_Files f
                           ON m.module_id = f.module_id
                    WHERE m.Status >= 4
                      AND m.Status NOT IN (8,9,10,11,12,13,14)
                )
                WHERE rn = 1
                ORDER BY SubmittedDate DESC";

                        viewName = "RecommendedView";
                    }

                    else if (status == 12)
                    {
                        query = @"
                            SELECT 
                                m.module_id, m.ModuleType, m.ModuleName, m.department_id, m.RequirementDesc,
                                m.Priority, m.ExpectedDate, m.SubmittedBy, m.SubmittedDate, m.Status, m.module_title,
                                f.FilePath, f.file_type, f.UploadedDate, f.file_data 
                            FROM MAAF_INT_CRF_MASTERTBL m
                            LEFT JOIN Maaf_int_CRF_Module_Files f 
                                   ON m.module_id = f.module_id
                            WHERE m.Status IN (8, 11, 12)
                            ORDER BY m.SubmittedDate DESC";

                        viewName = "RejectedView";
                    }

                    // 🔹 RETURNED – Returned by Tech Lead
                    else if (status == 14)
                    {
                        query = @"
                SELECT 
                    m.module_id, m.ModuleType, m.ModuleName, m.department_id, m.RequirementDesc,
                    m.Priority, m.ExpectedDate, m.SubmittedBy, m.SubmittedDate, m.Status, m.module_title,
                    f.FilePath, f.file_type, f.UploadedDate, f.file_data
                FROM MAAF_INT_CRF_MASTERTBL m
                LEFT JOIN Maaf_int_CRF_Module_Files f 
                       ON m.module_id = f.module_id
                WHERE m.Status = 10
                ORDER BY m.SubmittedDate DESC";

                        viewName = "ReturnedCRFView";
                    }

                    // 🔹 DEFAULT – All CRFs visible to Tech Lead
                    else
                    {
                        query = @"
                  
                            SELECT 
                                m.module_id, m.ModuleType, m.ModuleName, m.department_id, m.RequirementDesc,
                                m.Priority, m.ExpectedDate, m.SubmittedBy, m.SubmittedDate, m.Status, m.module_title,
                                f.FilePath, f.file_type, f.UploadedDate, f.file_data
                            FROM MAAF_INT_CRF_MASTERTBL m
                            LEFT JOIN Maaf_int_CRF_Module_Files f 
                                   ON m.module_id = f.module_id
                            WHERE m.Status >= 1
                            ORDER BY m.SubmittedDate DESC";

                        viewName = "TechleadCRF";
                    }

                    cmd.CommandText = query;

                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            brsList.Add(new BRSViewModel
                            {
                                Module_Id = Convert.ToInt32(reader["module_id"]),
                                ModuleType = Convert.ToString(reader["ModuleType"]),
                                ModuleName = Convert.ToString(reader["ModuleName"]),
                                DepartmentId = Convert.ToInt32(reader["department_id"]),
                                RequirementDesc = Convert.ToString(reader["RequirementDesc"]),
                                Priority = Convert.ToString(reader["Priority"]),
                                ExpectedDate = Convert.ToDateTime(reader["ExpectedDate"]),
                                SubmittedBy = Convert.ToInt32(reader["SubmittedBy"]),
                                SubmittedDate = Convert.ToDateTime(reader["SubmittedDate"]),
                                Module_Title = Convert.ToString(reader["module_title"]),
                                Status = Convert.ToInt32(reader["Status"]),
                                FilePath = reader["FilePath"] == DBNull.Value ? null : Convert.ToString(reader["FilePath"]),
                                FileType = reader["file_type"] == DBNull.Value ? null : Convert.ToString(reader["file_type"]),
                                FileUploadedDate = reader["UploadedDate"] == DBNull.Value
                                    ? (DateTime?)null
                                    : Convert.ToDateTime(reader["UploadedDate"]),
                                FileData = reader["file_data"] == DBNull.Value
                                    ? null
                                    : (byte[])reader["file_data"]
                            });
                        }
                    }
                }
            }

            return View(viewName, brsList);
        }


        



        [HttpGet]
        public ActionResult GetCRFTechleadProgressPartial(int module_id)
        {
            var model = new CRFProgressModel();

            string query = @"
                        SELECT
                            M.module_id, 
                            M.module_title, 
                            M.moduletype, 
                            M.modulename, 
                            M.status,
                            M.requirementdesc,
                            M.submittedby,
                            E.emp_name AS submittedby_name,
                            M.submitteddate,
                            R.bh_recom_date,
                            R.coor_recom_date,
                            R.tech_recom_date,
                            A.cfo_approv_date,
                            A.ceo_approv_date,
                            A.CFO_ID,
                            A.CEO_ID,
                            E_CFO.emp_name AS cfo_name,
                            E_CEO.emp_name AS ceo_name,
                            C.entered_date AS crf_created_date,
                            ASG.assign_date,
                            DEV.start_dt,
                            DEV.pause_dt,
                            DEV.complete_dt,
                            Q.qa_assigneddate AS crf_verifieddate,
                            Q.qa_startdate,
                            Q.qa_enddate,
                            Q.qa_verified_dt,
                            R.BH_ID,
                            E_BH.emp_name AS bh_name,
                            R.COORD_ID,
                            E_COOR.emp_name AS coor_name,
                            R.TECH_ID,
                            E_TECH.emp_name AS tech_name,
                            UAT.UAT_SENT_DT,
                            UAT.CLIENT_UAT_DT,
                            UAT.UAT_STATUS,
                            PROD.PROD_DT,
                            PROD.PROD_STATUS,
                            PROD.RELEASE_SENT_DT,
                            PROD.RELEASE_VER_DT,
                            PROD.CRF_CLOSE_DT,

                            CASE
                                WHEN M.status = 1 THEN 'CRF Requested'
                                WHEN M.status = 2 THEN 'Recommended by BH'
                                WHEN M.status = 3 THEN 'Recommended by Coordinator'
                                WHEN M.status = 4 THEN 'Recommended by Tech Lead'
                                WHEN M.status = 5 THEN 'Approved by CFO'
                                WHEN M.status = 6 THEN 'Approved by CEO'
                                WHEN M.status = 8 THEN 'Rejected by BH'
                                WHEN M.status = 9 THEN 'Returned by Coordinator'
                                WHEN M.status = 10 THEN 'Returned by Tech Lead'
                                WHEN M.status = 11 THEN 'Rejected by CFO'
                                WHEN M.status = 12 THEN 'Rejected by CEO'
                                WHEN M.status = 13 THEN 'Returned by CFO'
                                WHEN M.status = 14 THEN 'Returned by CEO'
                                WHEN M.status = 15 THEN 'CRF Created'
                                WHEN M.status = 16 THEN 'CRF Assigned'
                                WHEN M.status = 17 THEN 'Development Started'
                                WHEN M.status = 18 THEN 'Development Paused'
                                WHEN M.status = 19 THEN 'CRF Tasks In-Progress'
                                WHEN M.status = 20 THEN 'CRF Completed'
                                WHEN M.status = 21 THEN 'CRF Verified by Tech Lead'
                                WHEN M.status = 22 THEN 'Moved to QA'
                                WHEN M.status = 23 THEN 'QA Completed'
                                WHEN M.status = 24 THEN 'Test Summary Created'
                                WHEN M.status = 25 THEN 'QA Sent for Verification'
                                WHEN M.status = 26 THEN 'UAT Sent'
                                WHEN M.status = 27 THEN 'UAT Confirmed'
                                WHEN M.status = 28 THEN 'UAT Returned'
                                ELSE 'Unknown Status'
                            END AS status_label,

                            CASE
                                WHEN M.status IN(1) THEN 1
                                WHEN M.status IN(2) THEN 2
                                WHEN M.status IN(3) THEN 3
                                WHEN M.status IN(4) THEN 4
                                WHEN M.status IN(5) THEN 5
                                WHEN M.status IN(6) THEN 6
                                WHEN M.status = 15 THEN 7
                                WHEN M.status = 16 THEN 8
                                WHEN M.status = 17 THEN 9
                                WHEN M.status = 18 THEN 10
                                WHEN M.status = 19 THEN 11
                                WHEN M.status = 20 THEN 12
                                WHEN M.status = 21 THEN 13
                                WHEN M.status = 22 THEN 14
                                WHEN M.status = 23 THEN 15
                                WHEN M.status = 24 THEN 16
                                WHEN M.status = 25 THEN 17
                                WHEN M.status = 26 THEN 18
                                WHEN M.status = 27 THEN 19
                                WHEN M.status = 28 THEN 20
                                WHEN M.status = 29 THEN 21
                                WHEN M.status IN(8, 9) THEN 2
                                WHEN M.status = 10 THEN 3
                                WHEN M.status IN(11, 13) THEN 4
                                WHEN M.status IN(12, 14) THEN 5
                                ELSE 0
                            END AS current_step,

                            CASE
                                WHEN M.status IN(8, 11, 12) THEN 'danger'
                                WHEN M.status IN(9, 10, 13, 14) THEN 'warning'
                                WHEN M.status IN(15, 16, 17, 18, 19, 20, 21, 22) THEN 'info'
                                WHEN M.status = 23 THEN 'success'
                                WHEN M.status = 24 THEN 'success'
                                WHEN M.status = 25 THEN 'primary'
                                WHEN M.status = 26 THEN 'primary'
                                WHEN M.status = 27 THEN 'success'
                                WHEN M.status = 28 THEN 'warning'
                                WHEN M.status = 29 THEN 'success'
                                WHEN M.status IN(1, 2, 3, 4, 5, 6) THEN 'success'
                                ELSE 'secondary'
                            END AS color_code

                        FROM MAAF_INT_CRF_MASTERTBL M
                        LEFT JOIN MAAF_INT_CRF_RECOMMEND R ON M.module_id = R.module_id
                        LEFT JOIN MAAF_INT_CRF_APPROVAL A ON M.module_id = A.module_id
                        LEFT JOIN MAAF_INT_CRF_CREATION C ON M.module_id = C.module_id
                        LEFT JOIN MAAF_INT_CRF_QADETAILS Q ON M.module_id = Q.module_id
                        LEFT JOIN EMPLOYEE_MASTER E ON M.submittedby = E.emp_code
                        LEFT JOIN EMPLOYEE_MASTER E_BH ON R.BH_ID = E_BH.EMP_CODE
                        LEFT JOIN EMPLOYEE_MASTER E_COOR ON R.COORD_ID = E_COOR.EMP_CODE
                        LEFT JOIN EMPLOYEE_MASTER E_TECH ON R.TECH_ID = E_TECH.EMP_CODE
                        LEFT JOIN EMPLOYEE_MASTER E_CFO ON A.CFO_ID = E_CFO.EMP_CODE
                        LEFT JOIN EMPLOYEE_MASTER E_CEO ON A.CEO_ID = E_CEO.EMP_CODE
                        LEFT JOIN MAAF_INT_CRF_UATDETAILS UAT ON M.module_id = UAT.module_id
                        LEFT JOIN MAAF_INT_CRF_PRODDETAILS PROD ON M.module_id = PROD.module_id

                        LEFT JOIN MAAF_INT_CRF_ASSIGN ASG ON C.crf_id = ASG.crf_id
                        LEFT JOIN (
                        SELECT 
                            a.crf_id,
                            MAX(d.start_dt) AS start_dt,
                            MAX(d.pause_dt) AS pause_dt,
                            MAX(d.complete_dt) AS complete_dt
                        FROM MAAF_INT_CRF_ASSIGN a
                        JOIN MAAF_INT_CRF_DEVELOPERTASK d ON a.task_id = d.task_id
                        GROUP BY a.crf_id) DEV ON C.crf_id = DEV.crf_id
                            WHERE M.module_id = :module_id ORDER BY M.module_id DESC";


            MaafinDBHelper mdh = new MaafinDBHelper();
            mdh.Connection();

            using (var con = new OracleConnection(mdh.conStr1))
            {
                con.Open();
                using (var cmd = new OracleCommand(query, con))
                {
                    cmd.Parameters.Add(new OracleParameter("module_id", module_id));

                    using (var reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            model.module_id = Convert.ToInt32(reader["module_id"]);
                            model.Module_Title = reader["module_title"].ToString();
                            model.ModuleType = reader["moduletype"].ToString();
                            model.ModuleName = reader["modulename"].ToString();
                            model.Status = Convert.ToInt32(reader["status"]);
                            model.Status_Label = reader["status_label"].ToString();
                            model.Current_Step = Convert.ToInt32(reader["current_step"]);
                            model.Color_Code = reader["color_code"].ToString();
                            model.Requirement_Desc = reader["requirementdesc"]?.ToString();

                            model.Submitted_Date = reader["submitteddate"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["submitteddate"]);
                            model.BH_Recom_Date = reader["bh_recom_date"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["bh_recom_date"]);
                            model.Coor_Recom_Date = reader["coor_recom_date"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["coor_recom_date"]);
                            model.Tech_Recom_Date = reader["tech_recom_date"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["tech_recom_date"]);
                            model.CFO_Approve_Date = reader["cfo_approv_date"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["cfo_approv_date"]);
                            model.CEO_Approve_Date = reader["ceo_approv_date"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["ceo_approv_date"]);
                            model.CRF_Created_Date = reader["crf_created_date"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["crf_created_date"]);
                            model.Assign_Date = reader["assign_date"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["assign_date"]);
                            model.Start_Date = reader["start_dt"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["start_dt"]);
                            model.Pause_Date = reader["pause_dt"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["pause_dt"]);
                            model.Complete_Date = reader["complete_dt"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["complete_dt"]);
                            model.CRF_Verified_Date = reader["crf_verifieddate"] == DBNull.Value? (DateTime?)null : Convert.ToDateTime(reader["crf_verifieddate"]);
                            model.QA_Start_Date = reader["qa_startdate"] == DBNull.Value? (DateTime?)null : Convert.ToDateTime(reader["qa_startdate"]);
                            model.QA_End_Date = reader["qa_enddate"] == DBNull.Value? (DateTime?)null  : Convert.ToDateTime(reader["qa_enddate"]);
                            model.QA_Verified_Date = reader["qa_verified_dt"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["qa_verified_dt"]);
                           
                            model.Submitted_By_Code = reader["submittedby"] == DBNull.Value ? (int?)null : Convert.ToInt32(reader["submittedby"]);
                            model.Submitted_By_Name = reader["submittedby_name"]?.ToString();

                            model.BH_ID = reader["BH_ID"] == DBNull.Value ? (int?)null : Convert.ToInt32(reader["BH_ID"]);
                            model.BH_Name = reader["bh_name"]?.ToString();

                            model.COOR_ID = reader["COORD_ID"] == DBNull.Value ? (int?)null : Convert.ToInt32(reader["COORD_ID"]);
                            model.COOR_Name = reader["coor_name"]?.ToString();

                            model.TECH_ID = reader["TECH_ID"] == DBNull.Value ? (int?)null : Convert.ToInt32(reader["TECH_ID"]);
                            model.TECH_Name = reader["tech_name"]?.ToString();

                            model.CFO_ID = reader["CFO_ID"] == DBNull.Value ? (int?)null : Convert.ToInt32(reader["CFO_ID"]);
                            model.CFO_Name = reader["cfo_name"]?.ToString();

                            model.CEO_ID = reader["CEO_ID"] == DBNull.Value ? (int?)null : Convert.ToInt32(reader["CEO_ID"]);
                            model.CEO_Name = reader["ceo_name"]?.ToString();

                            model.UAT_Sent_Date = reader["UAT_SENT_DT"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["UAT_SENT_DT"]);
                            model.Client_UAT_Date = reader["CLIENT_UAT_DT"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["CLIENT_UAT_DT"]); // ✅ new line
                            model.Prod_Date = reader["PROD_DT"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["PROD_DT"]);

                            model.UAT_Status = reader["UAT_STATUS"] == DBNull.Value ? null : reader["UAT_STATUS"].ToString();
                            model.Prod_Status = reader["PROD_STATUS"] == DBNull.Value ? null : reader["PROD_STATUS"].ToString();

                            model.Release_Sent_Date = reader["RELEASE_SENT_DT"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["RELEASE_SENT_DT"]);
                            model.Release_Ver_Date = reader["RELEASE_VER_DT"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["RELEASE_VER_DT"]);
                            model.CRF_Close_Date = reader["CRF_CLOSE_DT"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["CRF_CLOSE_DT"]);

                        }
                    }
                }
            }

            return PartialView("GetCRFTechleadProgressPartial", model);
        }



        [HttpGet]
        public ActionResult CRF_TechleadTitle()
        {
            List<SelectBrsTitle> moduleList = new List<SelectBrsTitle>();

            try
            {
                MaafinDBHelper mdh = new MaafinDBHelper();
                mdh.Connection();
                string constr = mdh.conStr1;

                int userId = Convert.ToInt32(Session["user_id"]);

                using (OracleConnection con = new OracleConnection(constr))
                {
                    con.Open();

                    string query = "SELECT DISTINCT m.module_id,m.module_title FROM MAAF_INT_CRF_MASTERTBL m WHERE m.status = 3";
                    OracleCommand cmd = new OracleCommand(query, con);

                    cmd.Parameters.Add("user_id", OracleDbType.Int32).Value = userId;

                    using (OracleDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            string crfId = reader["module_id"].ToString();
                            string CRFTitle = reader["module_title"].ToString();
                            moduleList.Add(new SelectBrsTitle
                            {
                                Text = CRFTitle,
                                Value = crfId
                            });
                        }
                    }

                    con.Close();
                }

                return View(moduleList);
            }
            catch (Exception ex)
            {
                return View(new List<SelectBrsTitle>());
            }
        }

        [HttpGet]
        public ActionResult GetTechCRFDetails(string CRFid) // moduleId is brs_title here
        {
            List<BRSViewModel> brsList = new List<BRSViewModel>();

            try
            {
                MaafinDBHelper mdh = new MaafinDBHelper();
                mdh.Connection();
                string constr = mdh.conStr1;

                using (OracleConnection con = new OracleConnection(constr))
                {
                    con.Open();

                    using (var cmd = con.CreateCommand())
                    {
                        cmd.BindByName = true;
                        cmd.CommandText = @"
                SELECT 
                    m.module_id, m.ModuleType, m.ModuleName, m.department_id, m.RequirementDesc,
                    m.Priority, m.ExpectedDate, m.SubmittedBy, m.SubmittedDate, m.Status, m.module_title,
                    f.FilePath, f.file_type, f.UploadedDate, f.file_data,
                    r.bh_id, r.bh_remarks, r.bh_recom_date,
                    bh.EMP_NAME AS BH_NAME,
                    coord.EMP_NAME AS COORD_NAME,
                    r.coord_id,r.coord_remarks,r.coor_recom_date,
                    subm.EMP_NAME AS SubmittedBy_Name
                FROM MAAF_INT_CRF_MASTERTBL m
                LEFT JOIN Maaf_int_CRF_Module_Files f ON m.module_id = f.module_id
                LEFT JOIN MAAF_INT_CRF_RECOMMEND r ON m.module_id = r.module_id
                LEFT JOIN logininternal coord ON r.coord_id = coord.EMP_CODE
                LEFT JOIN logininternal bh ON r.bh_id = bh.EMP_CODE
                LEFT JOIN logininternal subm ON m.SubmittedBy = subm.EMP_CODE
                WHERE m.module_id = :CRFid
                ORDER BY m.SubmittedDate DESC";

                        cmd.Parameters.Add(new OracleParameter("CRFId", CRFid));

                        using (var reader = cmd.ExecuteReader())
                        {
                            Dictionary<int, BRSViewModel> crfMap = new Dictionary<int, BRSViewModel>();
                            while (reader.Read())
                            {
                                int crfId = Convert.ToInt32(reader["module_id"]);

                                if (!crfMap.ContainsKey(crfId))
                                {
                                    crfMap[crfId] = new BRSViewModel
                                    {
                                        Module_Id = crfId,
                                        ModuleType = Convert.ToString(reader["ModuleType"]),
                                        ModuleName = Convert.ToString(reader["ModuleName"]),
                                        DepartmentId = Convert.ToInt32(reader["department_id"]),
                                        RequirementDesc = Convert.ToString(reader["RequirementDesc"]),
                                        Priority = Convert.ToString(reader["Priority"]),
                                        ExpectedDate = Convert.ToDateTime(reader["ExpectedDate"]),
                                        SubmittedBy = Convert.ToInt32(reader["SubmittedBy"]),
                                        SubmittedDate = Convert.ToDateTime(reader["SubmittedDate"]),
                                        Module_Title = Convert.ToString(reader["module_title"]),
                                        Status = Convert.ToInt32(reader["Status"]),
                                        FilePath = reader["FilePath"] == DBNull.Value ? null : Convert.ToString(reader["FilePath"]),
                                        FileType = reader["file_type"] == DBNull.Value ? null : Convert.ToString(reader["file_type"]),
                                        FileUploadedDate = reader["UploadedDate"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["UploadedDate"]),
                                        FileData = reader["file_data"] == DBNull.Value ? null : (byte[])reader["file_data"],

                                        // New fields from MAAF_INT_CRF_RECOMMEND
                                        BHId = reader["bh_id"] == DBNull.Value ? 0 : Convert.ToInt32(reader["bh_id"]),
                                        BHRemarks = reader["bh_remarks"] == DBNull.Value ? null : Convert.ToString(reader["bh_remarks"]),
                                        BHRecomDate = reader["bh_recom_date"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["bh_recom_date"]),
                                        BH_Name = reader["BH_NAME"] == DBNull.Value ? null : reader["BH_NAME"].ToString(),
                                        Coord_Id = reader["coord_id"] == DBNull.Value ? 0 : Convert.ToInt32(reader["coord_id"]),
                                        Coord_Remarks = reader["coord_remarks"] == DBNull.Value ? null : Convert.ToString(reader["coord_remarks"]),
                                        CoorRecomDate = reader["coor_recom_date"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["coor_recom_date"]),
                                        Coord_Name = reader["COORD_NAME"] == DBNull.Value ? null : reader["COORD_NAME"].ToString(),
                                        SubmittedBy_Name = reader["SubmittedBy_Name"] == DBNull.Value ? null : reader["SubmittedBy_Name"].ToString()
                                    };
                                }

                                // Add file entry if exists
                                if (reader["FilePath"] != DBNull.Value)
                                {
                                    crfMap[crfId].Files.Add(new BRSFile
                                    {
                                        FilePath = Convert.ToString(reader["FilePath"]),
                                        FileType = Convert.ToString(reader["file_type"]),
                                        FileUploadedDate = reader["UploadedDate"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["UploadedDate"])
                                    });
                                }
                            }

                            brsList = crfMap.Values.ToList();
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                return Content("Error: " + ex.Message);
            }

            return PartialView("GetTechCRFDetails", brsList);
        }


       
        [HttpGet]
        
        [RoleAuthorize("Techlead")]
        public ActionResult ViewCRFFile(int moduleId)
        {
            MaafinDBHelper mdh = new MaafinDBHelper();
            mdh.Connection();
            string constr = mdh.conStr1;

            using (OracleConnection con = new OracleConnection(constr))
            {
                con.Open();
                using (var cmd = con.CreateCommand())
                {
                    cmd.CommandText = @"SELECT file_data, file_type 
                                FROM maaf_int_crf_module_files 
                                WHERE module_id = :moduleId";
                    cmd.Parameters.Add(new OracleParameter("moduleId", moduleId));

                    using (var reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            var fileBytes = reader["file_data"] as byte[];
                            var fileType = reader["file_type"].ToString();

                            return File(fileBytes, fileType); // 👈 returns blob as a file
                        }
                    }
                }
            }

            return HttpNotFound("File not found.");
        }




        [HttpPost]
        public ActionResult Tech_Recommendation(int CRFId, string TechRemarks, DateTime TargetDate, string Manhours)
        {
            try
            {
                if (Session["user_id"] == null)
                {
                    TempData["Error"] = "Session expired. Please log in again.";
                    return RedirectToAction("Login", "Login");
                }

                int TechId = Convert.ToInt32(Session["user_id"]);

                MaafinDBHelper mdh = new MaafinDBHelper();
                mdh.Connection();
                string constr = mdh.conStr1;

                using (OracleConnection con = new OracleConnection(constr))
                {
                    con.Open();

                    using (var cmdInsert = con.CreateCommand())
                    {
                        cmdInsert.CommandText = @"
                    UPDATE MAAF_INT_CRF_RECOMMEND
                    SET tech_id = :tech_id,
                        tech_remarks = :tech_remarks,
                        tech_recom_date = SYSDATE,
                        target_date = :target_date,
                        man_hours = :man_hours
                    WHERE module_id = :module_id
                      AND tech_id IS NULL";

                        cmdInsert.Parameters.Add("tech_id", OracleDbType.Int32).Value = TechId;
                        cmdInsert.Parameters.Add("tech_remarks", OracleDbType.Varchar2).Value = TechRemarks;
                        //cmdInsert.Parameters.Add("tech_recom_date", OracleDbType.Date).Value = DateTime.Now; 
                        //cmdInsert.Parameters.Add("tech_recom_date", OracleDbType.Date).Value = DateTime.Now; 
                        cmdInsert.Parameters.Add("target_date", OracleDbType.Date).Value = TargetDate;
                        cmdInsert.Parameters.Add("man_hours", OracleDbType.Decimal).Value = Convert.ToDecimal(Manhours);
                        cmdInsert.Parameters.Add("module_id", OracleDbType.Int32).Value = CRFId;

                        cmdInsert.ExecuteNonQuery();
                    }

                    using (var cmdUpdate = con.CreateCommand())
                    {
                        cmdUpdate.CommandText = @"
                    UPDATE MAAF_INT_CRF_MASTERTBL 
                    SET Status = 4 
                    WHERE module_id = :module_id";

                        cmdUpdate.Parameters.Add("module_id", OracleDbType.Int32).Value = CRFId;
                        cmdUpdate.ExecuteNonQuery();
                    }
                }

                TempData["Success"] = "Recommendation saved successfully.";
            }
            catch (Exception ex)
            {
                TempData["Error"] = "An error occurred: " + ex.Message;
            }

            return RedirectToAction("CRF_TechleadTitle");
        }


        [HttpPost]
        public ActionResult Tech_Return(int CRFId, string TechRemarks, DateTime TargetDate, string Manhours)
        {
            try
            {
                if (Session["user_id"] == null)
                {
                    TempData["Error"] = "Session expired. Please log in again.";
                    return RedirectToAction("Login", "Login");
                }

                int TechId = Convert.ToInt32(Session["user_id"]);

                MaafinDBHelper mdh = new MaafinDBHelper();
                mdh.Connection();
                string constr = mdh.conStr1;

                using (OracleConnection con = new OracleConnection(constr))
                {
                    con.Open();

                    // Insert into MAAF_INT_CRF_RECOMMEND with TECH_RECOM_DATE = SYSDATE explicitly
                    using (var cmdInsert = con.CreateCommand())
                    {
                        cmdInsert.CommandText = @"
                    UPDATE MAAF_INT_CRF_RECOMMEND
                    SET tech_id = :tech_id,
                        tech_remarks = :tech_remarks,
                        tech_recom_date = SYSDATE,
                        target_date = :target_date,
                        man_hours = :man_hours
                    WHERE module_id = :module_id
                      AND tech_id IS NULL";

                        cmdInsert.Parameters.Add("tech_id", TechId);
                        cmdInsert.Parameters.Add("tech_remarks", TechRemarks);
                        cmdInsert.Parameters.Add("target_date", TargetDate);
                        cmdInsert.Parameters.Add("man_hours", Manhours);
                        cmdInsert.Parameters.Add("module_id", CRFId);

                        cmdInsert.ExecuteNonQuery();
                    }

                    // Update CRF status to 10
                    using (var cmdUpdate = con.CreateCommand())
                    {
                        cmdUpdate.CommandText = @"
                    UPDATE MAAF_INT_CRF_MASTERTBL 
                    SET Status = 10  
                    WHERE module_id = :module_id";

                        cmdUpdate.Parameters.Add("module_id", CRFId);
                        cmdUpdate.ExecuteNonQuery();
                    }
                }

                TempData["Success"] = "Return saved successfully.";
            }
            catch (Exception ex)
            {
                TempData["Error"] = "An error occurred: " + ex.Message;
            }

            return RedirectToAction("CRF_TechleadTitle"); // or your main page
        }

        [HttpGet]
        public ActionResult CRFTechProgress()
        {
            List<SelectBrsTitle> moduleList = new List<SelectBrsTitle>();

            try
            {
                MaafinDBHelper mdh = new MaafinDBHelper();
                mdh.Connection();
                string constr = mdh.conStr1;

                using (OracleConnection con = new OracleConnection(constr))
                {
                    con.Open();

                    string query = "SELECT DISTINCT module_id, module_title FROM MAAF_INT_CRF_MASTERTBL m";
                    OracleCommand cmd = new OracleCommand(query, con);

                    using (OracleDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            string CRFTitle = reader["module_title"].ToString();
                            moduleList.Add(new SelectBrsTitle
                            {
                                Text = reader["module_title"].ToString(),
                                Value = reader["module_id"].ToString()
                            });
                        }
                    }

                    con.Close();
                }

                return View(moduleList);
            }
            catch (Exception ex)
            {
                return View(new List<SelectBrsTitle>());
            }
        }


       



        [HttpGet]
        public ActionResult CreateCRF()
        {
            try
            {
                List<SelectListItem> moduleList = new List<SelectListItem>();
                List<SelectBrsTitle> developerList = new List<SelectBrsTitle>();

                MaafinDBHelper mdh = new MaafinDBHelper();
                mdh.Connection();
                string constr = mdh.conStr1;

                // ✅ Get the currently logged-in user ID from Session to exclude from the list
                string currentUserId = Session["user_id"]?.ToString() ?? "";

                using (OracleConnection con = new OracleConnection(constr))
                {
                    con.Open();

                    // 🔹 Get Module Titles
                    string query = "SELECT DISTINCT m.module_id, m.module_title FROM MAAF_INT_CRF_MASTERTBL m WHERE m.status in (33,6)";
                    using (OracleCommand cmd = new OracleCommand(query, con))
                    using (OracleDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            moduleList.Add(new SelectListItem
                            {
                                Value = reader["module_id"].ToString(),
                                Text = reader["module_title"].ToString()
                            });
                        }
                    }

                    // 🔹 Get Developers List - Enhanced Filtering
                    // We exclude specific Post IDs (975, 520) AND the currently logged-in Techlead (:techId)
                    string devQuery = @"SELECT m.emp_code, m.emp_name 
                                FROM employee_master m 
                                WHERE m.department_id = 738 
                                  AND m.status_id = 1 
                                  AND m.post_id NOT IN (975, 520)
                                  AND m.emp_code != :techId"; // ✅ Exclude the person creating the CRF

                    using (OracleCommand devCmd = new OracleCommand(devQuery, con))
                    {
                        devCmd.Parameters.Add(new OracleParameter("techId", currentUserId));

                        using (OracleDataReader devReader = devCmd.ExecuteReader())
                        {
                            while (devReader.Read())
                            {
                                developerList.Add(new SelectBrsTitle
                                {
                                    Value = devReader["emp_code"].ToString(),
                                    Text = devReader["emp_name"].ToString()
                                });
                            }
                        }
                    }
                    con.Close();
                }

                ViewBag.CRFTitles = moduleList;
                ViewBag.DeveloperList = developerList;
                return View();
            }
            catch (Exception ex)
            {
                ViewBag.CRFTitles = new List<SelectListItem>();
                ViewBag.DeveloperList = new List<SelectBrsTitle>();
                return View();
            }
        }
        [HttpGet]
        public ActionResult GetTechCRFDetailsForCRFCreation(string CRFId) // moduleId is brs_title here
        {
            List<BRSViewModel> brsList = new List<BRSViewModel>();

            try
            {
                MaafinDBHelper mdh = new MaafinDBHelper();
                mdh.Connection();
                string constr = mdh.conStr1;

                using (OracleConnection con = new OracleConnection(constr))
                {
                    con.Open();

                    using (var cmd = con.CreateCommand())
                    {
                        cmd.BindByName = true;
                        cmd.CommandText = @"
                                                SELECT 
                                                m.module_id,
                                                m.ModuleType,
                                                m.ModuleName,
                                                m.department_id,
                                                m.RequirementDesc,
                                                m.Priority,
                                                m.ExpectedDate,
                                                m.SubmittedBy,
                                                subm.EMP_NAME AS SubmittedBy_Name,
                                                m.SubmittedDate,
                                                m.Status,
                                                m.module_title,

                                                -- File details
                                                f.FilePath,
                                                f.file_type,
                                                f.UploadedDate,

                                                -- Recommendation details
                                                r.bh_id,
                                                r.bh_remarks,
                                                r.bh_recom_date,
                                                r.coord_id,
                                                r.coord_remarks,
                                                r.coor_recom_date,
                                                r.tech_id,
                                                r.tech_remarks,
                                                r.tech_recom_date,
                                                r.target_date,
                                                r.man_hours,

                                                -- Approval details
                                                a.cfo_id,
                                                a.cfo_remarks,
                                                a.cfo_approv_date,
                                                a.ceo_id,
                                                a.ceo_remarks,
                                                a.ceo_approv_date,

                                                -- Employee names
                                                bh.EMP_NAME AS BH_NAME,
                                                coord.EMP_NAME AS COORD_NAME,
                                                tech.EMP_NAME AS TECH_NAME,
                                                cfo.EMP_NAME AS CFO_NAME,
                                                ceo.EMP_NAME AS CEO_NAME

                                            FROM MAAF_INT_CRF_MASTERTBL m

                                            -- File attachments
                                            LEFT JOIN Maaf_int_CRF_Module_Files f ON m.module_id = f.module_id

                                            -- Recommendation info
                                            LEFT JOIN MAAF_INT_CRF_RECOMMEND r ON m.module_id = r.module_id

                                            -- Approval info (like CFO)
                                            LEFT JOIN MAAF_INT_CRF_APPROVAL a ON m.module_id = a.module_id

                                            -- Join logininternal for employee names
                                            LEFT JOIN logininternal subm ON m.SubmittedBy = subm.EMP_CODE
                                            LEFT JOIN logininternal bh ON r.bh_id = bh.EMP_CODE
                                            LEFT JOIN logininternal coord ON r.coord_id = coord.EMP_CODE
                                            LEFT JOIN logininternal tech ON r.tech_id = tech.EMP_CODE
                                            LEFT JOIN logininternal cfo ON a.cfo_id = cfo.EMP_CODE
                                            LEFT JOIN logininternal ceo ON a.ceo_id = ceo.EMP_CODE

                                            -- Filter by CRF Title
                                            WHERE m.module_id = :CRFid

                                            -- Most recent submission first
                                            ORDER BY m.SubmittedDate DESC";

                        cmd.Parameters.Add(new OracleParameter("CRFId", CRFId));

                        using (var reader = cmd.ExecuteReader())
                        {
                            Dictionary<int, BRSViewModel> crfMap = new Dictionary<int, BRSViewModel>();
                            while (reader.Read())
                            {
                                int crfId = Convert.ToInt32(reader["module_id"]);

                                if (!crfMap.ContainsKey(crfId))
                                {
                                    crfMap[crfId] = new BRSViewModel
                                    {
                                        Module_Id = crfId,
                                        ModuleType = Convert.ToString(reader["ModuleType"]),
                                        ModuleName = Convert.ToString(reader["ModuleName"]),
                                        DepartmentId = Convert.ToInt32(reader["department_id"]),
                                        RequirementDesc = Convert.ToString(reader["RequirementDesc"]),
                                        Priority = Convert.ToString(reader["Priority"]),
                                        ExpectedDate = Convert.ToDateTime(reader["ExpectedDate"]),
                                        SubmittedBy = Convert.ToInt32(reader["SubmittedBy"]),
                                        SubmittedDate = Convert.ToDateTime(reader["SubmittedDate"]),
                                        Module_Title = Convert.ToString(reader["module_title"]),
                                        Status = Convert.ToInt32(reader["Status"]),
                                        FilePath = reader["FilePath"] == DBNull.Value ? null : Convert.ToString(reader["FilePath"]),
                                        FileType = reader["file_type"] == DBNull.Value ? null : Convert.ToString(reader["file_type"]),
                                        FileUploadedDate = reader["UploadedDate"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["UploadedDate"]),

                                        // New fields from MAAF_INT_CRF_RECOMMEND
                                        BHId = reader["bh_id"] == DBNull.Value ? 0 : Convert.ToInt32(reader["bh_id"]),
                                        BHRemarks = reader["bh_remarks"] == DBNull.Value ? null : Convert.ToString(reader["bh_remarks"]),
                                        BHRecomDate = reader["bh_recom_date"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["bh_recom_date"]),
                                        Coord_Id = reader["coord_id"] == DBNull.Value ? 0 : Convert.ToInt32(reader["coord_id"]),
                                        Coord_Remarks = reader["coord_remarks"] == DBNull.Value ? null : Convert.ToString(reader["coord_remarks"]),
                                        CoorRecomDate = reader["coor_recom_date"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["coor_recom_date"]),
                                        Tech_Id = reader["tech_id"] == DBNull.Value ? 0 : Convert.ToInt32(reader["tech_id"]),
                                        Tech_Remarks = reader["tech_remarks"] == DBNull.Value ? null : Convert.ToString(reader["tech_remarks"]),
                                        TechRecomDate = reader["tech_recom_date"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["tech_recom_date"]),
                                        TargetDate = reader["target_date"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["target_date"]),
                                        ManHours = reader["man_hours"] == DBNull.Value ? null : Convert.ToString(reader["man_hours"]),
                                        Cfo_Id = reader["cfo_id"] == DBNull.Value ? 0 : Convert.ToInt32(reader["cfo_id"]),
                                        Cfo_Remarks = reader["cfo_remarks"] == DBNull.Value ? null : Convert.ToString(reader["cfo_remarks"]),
                                        CfoApprovDate = reader["cfo_approv_date"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["cfo_approv_date"]),
                                        Ceo_Id = reader["ceo_id"] == DBNull.Value ? 0 : Convert.ToInt32(reader["ceo_id"]),
                                        Ceo_Remarks = reader["ceo_remarks"] == DBNull.Value ? null : Convert.ToString(reader["ceo_remarks"]),
                                        CeoApprovDate = reader["ceo_approv_date"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["ceo_approv_date"]),
                                        BH_Name = reader["BH_NAME"] == DBNull.Value ? null : reader["BH_NAME"].ToString(),
                                        Coord_Name = reader["COORD_NAME"] == DBNull.Value ? null : reader["COORD_NAME"].ToString(),
                                        Tech_Name = reader["TECH_NAME"] == DBNull.Value ? null : reader["TECH_NAME"].ToString(),
                                        CFO_Name = reader["CFO_NAME"] == DBNull.Value ? null : reader["CFO_NAME"].ToString(),
                                        CEO_Name = reader["CEO_NAME"] == DBNull.Value ? null : reader["CEO_NAME"].ToString(),
                                        SubmittedBy_Name = reader["SubmittedBy_Name"] == DBNull.Value ? null : reader["SubmittedBy_Name"].ToString()

                                    };
                                }

                                // Add file entry if exists
                                if (reader["FilePath"] != DBNull.Value)
                                {
                                    crfMap[crfId].Files.Add(new BRSFile
                                    {
                                        FilePath = Convert.ToString(reader["FilePath"]),
                                        FileType = Convert.ToString(reader["file_type"]),
                                        FileUploadedDate = reader["UploadedDate"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["UploadedDate"])
                                    });
                                }
                            }

                            brsList = crfMap.Values.ToList();
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                return Content("Error: " + ex.Message);
            }

            return PartialView("GetTechCRFDetailsForCRFCreation", brsList);
        }


        [HttpPost]
        public ActionResult SubmitCreatedCRF(CRFViewModel model)
        {
            try
            {
                if (Session["user_id"] == null)
                {
                    TempData["Error"] = "Session expired. Please log in again.";
                    return RedirectToAction("Login", "Login");
                }

                int enteredBy = Convert.ToInt32(Session["user_id"]);

                MaafinDBHelper mdh = new MaafinDBHelper();
                mdh.Connection();
                string constr = mdh.conStr1;

                using (OracleConnection con = new OracleConnection(constr))
                {
                    con.Open();
                    using (OracleTransaction transaction = con.BeginTransaction())
                    {
                        try
                        {
                            // 1️⃣ Insert the main CRF record (as a "parent" row)
                            using (OracleCommand crfCmd = con.CreateCommand())
                            {
                                crfCmd.Transaction = transaction;
                                crfCmd.CommandText = @"
                                        INSERT INTO MAAF_INT_CRF_CREATION (
                                        crf_id, module_id, module_title, ASS_CRF_TITLE, DEV_START, DEV_END,
                                        QA_START, QA_END, TARGET_DATE, MAN_HOURS, DEVELOPER, DESCRIPTION,
                                        ENTERED_BY, ENTERED_DATE,STATUS
                                    )
                                    VALUES (
                                        crf_id.NEXTVAL, :module_id, :module_title, :ASS_CRF_TITLE, :DEV_START, :DEV_END,
                                        :QA_START, :QA_END, :TARGET_DATE, :MAN_HOURS, :DEVELOPER, :DESCRIPTION,
                                        :ENTERED_BY, SYSDATE, :STATUS
                                    )";

                                crfCmd.Parameters.Add("module_id", OracleDbType.Varchar2).Value = model.module_id ?? "";
                                crfCmd.Parameters.Add("module_title", OracleDbType.Varchar2).Value = model.module_title ?? "";
                                crfCmd.Parameters.Add("ASS_CRF_TITLE", OracleDbType.Varchar2).Value = model.ASS_CRF_TITLE ?? "";
                                crfCmd.Parameters.Add("DEV_START", OracleDbType.Date).Value = model.DEV_START ?? (object)DBNull.Value;
                                crfCmd.Parameters.Add("DEV_END", OracleDbType.Date).Value = model.DEV_END ?? (object)DBNull.Value;
                                crfCmd.Parameters.Add("QA_START", OracleDbType.Date).Value = model.QA_START ?? (object)DBNull.Value;
                                crfCmd.Parameters.Add("QA_END", OracleDbType.Date).Value = model.QA_END ?? (object)DBNull.Value;
                                crfCmd.Parameters.Add("TARGET_DATE", OracleDbType.Date).Value = model.TARGET_DATE ?? (object)DBNull.Value;
                                crfCmd.Parameters.Add("MAN_HOURS", OracleDbType.Varchar2).Value = model.MAN_HOURS ?? "";
                                crfCmd.Parameters.Add("DEVELOPER", OracleDbType.Varchar2).Value = model.DEVELOPER ?? "";
                                crfCmd.Parameters.Add("DESCRIPTION", OracleDbType.Varchar2).Value = model.DESCRIPTION ?? "";
                                crfCmd.Parameters.Add("ENTERED_BY", OracleDbType.Int32).Value = enteredBy;
                                crfCmd.Parameters.Add("STATUS", OracleDbType.Int32).Value = 0;


                                crfCmd.ExecuteNonQuery();
                            }
                            
                            if (model.Tasks != null && model.Tasks.Any())
                            {
                                foreach (var task in model.Tasks)
                                {
                                    using (OracleCommand taskCmd = con.CreateCommand())
                                    {
                                        taskCmd.Transaction = transaction;
                                        taskCmd.CommandText = @"
                                    INSERT INTO MAAF_INT_CRF_CREATION (
                                        crf_id, module_id, module_title, ASS_CRF_TITLE, DEV_START, DEV_END,
                                        QA_START, QA_END, TARGET_DATE, MAN_HOURS, DEVELOPER, DESCRIPTION,
                                        ENTERED_BY, ENTERED_DATE, STATUS
                                    )
                                    VALUES (
                                        crf_id.NEXTVAL, :module_id, :module_title, :ASS_CRF_TITLE, :DEV_START, :DEV_END,
                                        :QA_START, :QA_END, :TARGET_DATE, :MAN_HOURS, :DEVELOPER, :DESCRIPTION,
                                        :ENTERED_BY, SYSDATE, :STATUS
                                    )";

                                        taskCmd.Parameters.Add("module_id", OracleDbType.Varchar2).Value = model.module_id ?? "";
                                        taskCmd.Parameters.Add("module_title", OracleDbType.Varchar2).Value = model.module_title ?? "";

                                        taskCmd.Parameters.Add("ASS_CRF_TITLE", OracleDbType.Varchar2).Value = task.ASS_CRF_TITLE ?? "";
                                        taskCmd.Parameters.Add("DEV_START", OracleDbType.Date).Value = task.DEV_START ?? (object)DBNull.Value;
                                        taskCmd.Parameters.Add("DEV_END", OracleDbType.Date).Value = task.DEV_END ?? (object)DBNull.Value;
                                        taskCmd.Parameters.Add("QA_START", OracleDbType.Date).Value = task.QA_START ?? (object)DBNull.Value;
                                        taskCmd.Parameters.Add("QA_END", OracleDbType.Date).Value = task.QA_END ?? (object)DBNull.Value;
                                        taskCmd.Parameters.Add("TARGET_DATE", OracleDbType.Date).Value = task.TARGET_DATE ?? (object)DBNull.Value;
                                        taskCmd.Parameters.Add("MAN_HOURS", OracleDbType.Varchar2).Value = task.MAN_HOURS ?? "";
                                        taskCmd.Parameters.Add("DEVELOPER", OracleDbType.Varchar2).Value = task.DEVELOPER ?? "";
                                        taskCmd.Parameters.Add("DESCRIPTION", OracleDbType.Varchar2).Value = task.DESCRIPTION ?? "";
                                        taskCmd.Parameters.Add("ENTERED_BY", OracleDbType.Int32).Value = enteredBy;
                                        taskCmd.Parameters.Add("STATUS", OracleDbType.Int32).Value = 0;

                                        taskCmd.ExecuteNonQuery();
                                    }
                                }
                            }
                            //Update CRF status to 15 - Created CRF
                            using (var cmdUpdate = con.CreateCommand())
                            {
                                cmdUpdate.CommandText = @"
                                   UPDATE MAAF_INT_CRF_MASTERTBL 
                                   SET Status = 15  
                                   WHERE module_id = :module_id";

                                cmdUpdate.Parameters.Add("module_id", OracleDbType.Varchar2).Value = model.module_id;
                                cmdUpdate.ExecuteNonQuery();
                            }

                            transaction.Commit();
                            TempData["Success"] = "CRF tasks inserted successfully.";
                        }
                        catch (Exception ex)
                        {
                            transaction.Rollback();
                            TempData["Error"] = "Transaction failed: " + ex.Message;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                TempData["Error"] = "An error occurred: " + ex.Message;
            }

            return RedirectToAction("CreateCRF");
        }


        [HttpGet]
        public ActionResult CreatedCRFList() // moduleId is brs_title here
        {
            List<BRSViewModel> brsList = new List<BRSViewModel>();

            try
            {
                MaafinDBHelper mdh = new MaafinDBHelper();
                mdh.Connection();
                string constr = mdh.conStr1;

                using (OracleConnection con = new OracleConnection(constr))
                {
                    con.Open();

                    using (var cmd = con.CreateCommand())
                    {
                        cmd.BindByName = true;
                        cmd.CommandText = @"
                                            SELECT
                                        c.crf_id,
                                        c.module_id,
                                        c.module_title,
                                        c.ASS_CRF_TITLE,
                                        c.DEV_START,
                                        c.DEV_END,
                                        c.QA_START,
                                        c.QA_END,
                                        c.TARGET_DATE,
                                        c.MAN_HOURS,
                                        c.DEVELOPER,
                                        dev_emp.emp_name AS DEVELOPER_NAME,
                                        c.DESCRIPTION,
                                        c.ENTERED_BY,
                                        ent_emp.emp_name AS ENTERED_BY_NAME,
                                        c.ENTERED_DATE,
                                        c.status AS crf_status,
    
                                        m.ModuleType,
                                        m.ModuleName,
                                        m.department_id,
                                        m.RequirementDesc,
                                        m.Priority,
                                        m.ExpectedDate,
                                        m.SubmittedBy,
                                        m.SubmittedDate,
                                        m.module_title,
    
                                        f.FilePath,
                                        f.file_type,
                                        f.UploadedDate
                                    FROM
                                        MAAF_INT_CRF_CREATION c
                                    JOIN
                                        MAAF_INT_CRF_MASTERTBL m ON c.module_id = m.module_id
                                    LEFT JOIN
                                        Maaf_int_CRF_Module_Files f ON m.module_id = f.module_id
                                    LEFT JOIN
                                        EMPLOYEE_MASTER dev_emp ON c.DEVELOPER = dev_emp.emp_code

                                    LEFT JOIN
                                        EMPLOYEE_MASTER ent_emp ON c.ENTERED_BY = ent_emp.emp_code
                                    WHERE
                                        c.status = 0
                                    ORDER BY
                                        c.crf_id DESC";

                        using (var reader = cmd.ExecuteReader())
                        {
                            Dictionary<int, BRSViewModel> crfMap = new Dictionary<int, BRSViewModel>();
                            while (reader.Read())
                            {
                                int crf_id = Convert.ToInt32(reader["crf_id"]);

                                if (!crfMap.ContainsKey(crf_id))
                                {
                                    crfMap[crf_id] = new BRSViewModel
                                    {
                                        crf_id = reader["crf_id"] == DBNull.Value ? 0 : Convert.ToInt32(reader["crf_id"]),
                                        Module_Id = reader["module_id"] == DBNull.Value ? 0 : Convert.ToInt32(reader["module_id"]),
                                        module_title = Convert.ToString(reader["module_title"]),
                                        ASS_CRF_TITLE = Convert.ToString(reader["ASS_CRF_TITLE"]),
                                        DEV_START = reader["DEV_START"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["DEV_START"]),
                                        DEV_END = reader["DEV_END"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["DEV_END"]),
                                        QA_START = reader["QA_START"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["QA_START"]),
                                        QA_END = reader["QA_END"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["QA_END"]),
                                        MAN_HOURS = Convert.ToString(reader["MAN_HOURS"]),
                                        TARGET_DATE = reader["TARGET_DATE"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["TARGET_DATE"]),
                                        DEVELOPER = Convert.ToString(reader["DEVELOPER"]),
                                        DESCRIPTION = Convert.ToString(reader["DESCRIPTION"]),
                                        ENTERED_BY = Convert.ToString(reader["ENTERED_BY"]),
                                        ENTERED_DATE = reader["ENTERED_DATE"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["ENTERED_DATE"]),
                                        crf_status = reader["crf_status"] == DBNull.Value ? 0 : Convert.ToInt32(reader["crf_status"]),
                                        ModuleType = Convert.ToString(reader["ModuleType"]),
                                        ModuleName = Convert.ToString(reader["ModuleName"]),
                                        DepartmentId = Convert.ToInt32(reader["department_id"]),
                                        RequirementDesc = Convert.ToString(reader["RequirementDesc"]),
                                        Priority = Convert.ToString(reader["Priority"]),
                                        ExpectedDate = Convert.ToDateTime(reader["ExpectedDate"]),
                                        SubmittedBy = Convert.ToInt32(reader["SubmittedBy"]),
                                        SubmittedDate = Convert.ToDateTime(reader["SubmittedDate"]),
                                        Module_Title = Convert.ToString(reader["module_title"]),
                                        FilePath = reader["FilePath"] == DBNull.Value ? null : Convert.ToString(reader["FilePath"]),
                                        FileType = reader["file_type"] == DBNull.Value ? null : Convert.ToString(reader["file_type"]),
                                        FileUploadedDate = reader["UploadedDate"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["UploadedDate"]),
                                        DEVELOPER_NAME = reader["DEVELOPER_NAME"] == DBNull.Value ? null : Convert.ToString(reader["DEVELOPER_NAME"]),
                                        ENTERED_BY_NAME = reader["ENTERED_BY_NAME"] == DBNull.Value ? null : Convert.ToString(reader["ENTERED_BY_NAME"])
                                    };
                                }

                                // Add file entry if exists
                                if (reader["FilePath"] != DBNull.Value)
                                {
                                    crfMap[crf_id].Files.Add(new BRSFile
                                    {
                                        FilePath = Convert.ToString(reader["FilePath"]),
                                        FileType = Convert.ToString(reader["file_type"]),
                                        FileUploadedDate = reader["UploadedDate"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["UploadedDate"])
                                    });
                                }
                            }

                            brsList = crfMap.Values.ToList();
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                return Content("Error: " + ex.Message);
            }

            return PartialView("CreatedCRFList", brsList);
        }

        [HttpGet]
        public ActionResult CRFAssign(int CrfId, string TaskTitle = null, string TaskDescription = null, DateTime? StartDate = null, DateTime? EndDate = null, int? ManHours = null)
        {
            List<BRSViewModel> brsList = new List<BRSViewModel>();

            try
            {
                MaafinDBHelper mdh = new MaafinDBHelper();
                mdh.Connection();
                string constr = mdh.conStr1;

                using (OracleConnection con = new OracleConnection(constr))
                {
                    con.Open();

                    using (var cmd = con.CreateCommand())
                    {
                        cmd.BindByName = true;
                        cmd.CommandText = @"
                                        SELECT
                                        c.crf_id,
                                        c.module_id,
                                        c.module_title,
                                        C.ASS_CRF_TITLE,
                                        c.DEV_START,
                                        c.DEV_END,
                                        c.QA_START,
                                        c.QA_END,
                                        c.TARGET_DATE,
                                        c.MAN_HOURS,
                                        c.DEVELOPER,
                                        dev_emp.emp_name AS DEVELOPER_NAME,
                                        c.DESCRIPTION,
                                        c.ENTERED_BY,
                                        ent_emp.emp_name AS ENTERED_BY_NAME,
                                        c.ENTERED_DATE,
    
                                        m.ModuleType,
                                        m.ModuleName,
                                        m.department_id,
                                        m.RequirementDesc,
                                        m.Priority,
                                        m.ExpectedDate,
                                        m.SubmittedBy,
                                        m.SubmittedDate,
                                        m.Status,
                                        m.module_title,
    
                                        f.FilePath,
                                        f.file_type,
                                        f.UploadedDate
                                    FROM
                                        MAAF_INT_CRF_CREATION c
                                    JOIN
                                        MAAF_INT_CRF_MASTERTBL m ON c.module_id = m.module_id
                                    LEFT JOIN
                                        Maaf_int_CRF_Module_Files f ON m.module_id = f.module_id
                                    LEFT JOIN
                                        EMPLOYEE_MASTER dev_emp ON c.DEVELOPER = dev_emp.emp_code

                                    LEFT JOIN
                                        EMPLOYEE_MASTER ent_emp ON c.ENTERED_BY = ent_emp.emp_code
                                    WHERE c.crf_id = :crf_id 
                                    ORDER BY
                                        c.crf_id DESC";

                        cmd.Parameters.Add(new OracleParameter("crf_id", CrfId));

                        using (var reader = cmd.ExecuteReader())
                        {
                            Dictionary<int, BRSViewModel> crfMap = new Dictionary<int, BRSViewModel>();
                            while (reader.Read())
                            {
                                int crf_id = Convert.ToInt32(reader["crf_id"]);

                                if (!crfMap.ContainsKey(crf_id))
                                {
                                    crfMap[crf_id] = new BRSViewModel
                                    {
                                        crf_id = reader["crf_id"] == DBNull.Value ? 0 : Convert.ToInt32(reader["crf_id"]),
                                        Module_Id = reader["module_id"] == DBNull.Value ? 0 : Convert.ToInt32(reader["module_id"]),
                                        module_title = Convert.ToString(reader["module_title"]),
                                        ASS_CRF_TITLE = Convert.ToString(reader["ASS_CRF_TITLE"]),
                                        DEV_START = reader["DEV_START"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["DEV_START"]),
                                        DEV_END = reader["DEV_END"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["DEV_END"]),
                                        QA_START = reader["QA_START"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["QA_START"]),
                                        QA_END = reader["QA_END"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["QA_END"]),
                                        MAN_HOURS = Convert.ToString(reader["MAN_HOURS"]),
                                        TARGET_DATE = reader["TARGET_DATE"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["TARGET_DATE"]),
                                        DEVELOPER = Convert.ToString(reader["DEVELOPER"]),
                                        DESCRIPTION = Convert.ToString(reader["DESCRIPTION"]),
                                        ENTERED_BY = Convert.ToString(reader["ENTERED_BY"]),
                                        ENTERED_DATE = reader["ENTERED_DATE"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["ENTERED_DATE"]),
                                        ModuleType = Convert.ToString(reader["ModuleType"]),
                                        ModuleName = Convert.ToString(reader["ModuleName"]),
                                        DepartmentId = Convert.ToInt32(reader["department_id"]),
                                        RequirementDesc = Convert.ToString(reader["RequirementDesc"]),
                                        Priority = Convert.ToString(reader["Priority"]),
                                        ExpectedDate = Convert.ToDateTime(reader["ExpectedDate"]),
                                        SubmittedBy = Convert.ToInt32(reader["SubmittedBy"]),
                                        SubmittedDate = Convert.ToDateTime(reader["SubmittedDate"]),
                                        Module_Title = Convert.ToString(reader["module_title"]),
                                        Status = Convert.ToInt32(reader["Status"]),
                                        FilePath = reader["FilePath"] == DBNull.Value ? null : Convert.ToString(reader["FilePath"]),
                                        FileType = reader["file_type"] == DBNull.Value ? null : Convert.ToString(reader["file_type"]),
                                        FileUploadedDate = reader["UploadedDate"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["UploadedDate"]),
                                        DEVELOPER_NAME = reader["DEVELOPER_NAME"] == DBNull.Value ? null : Convert.ToString(reader["DEVELOPER_NAME"]),
                                        ENTERED_BY_NAME = reader["ENTERED_BY_NAME"] == DBNull.Value ? null : Convert.ToString(reader["ENTERED_BY_NAME"])
                                    };
                                }

                                // Add file entry if exists
                                if (reader["FilePath"] != DBNull.Value)
                                {
                                    crfMap[crf_id].Files.Add(new BRSFile
                                    {
                                        FilePath = Convert.ToString(reader["FilePath"]),
                                        FileType = Convert.ToString(reader["file_type"]),
                                        FileUploadedDate = reader["UploadedDate"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["UploadedDate"])
                                    });
                                }
                            }

                            brsList = crfMap.Values.ToList();
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                return Content("Error: " + ex.Message);
            }

            return PartialView("CRFAssign", brsList.FirstOrDefault());
        }


        [HttpPost]
        public JsonResult ReworkCRF(int moduleId, int crfId)
        {
            try
            {
                MaafinDBHelper mdh = new MaafinDBHelper();
                mdh.Connection();
                string constr = mdh.conStr1;

                using (OracleConnection con = new OracleConnection(constr))
                {
                    con.Open();
                    using (OracleTransaction trans = con.BeginTransaction())
                    {
                        try
                        {
                            using (OracleCommand cmd = con.CreateCommand())
                            {
                                cmd.Transaction = trans;
                                cmd.BindByName = true;

                                // 1. Update QA DETAILS (Techlead Completed List)
                                // Setting to 1 removes it from "Completed (Status 3)"
                                cmd.CommandText = @"UPDATE MAAF_INT_CRF_QADETAILS 
                                          SET STATUS = 0 
                                          WHERE MODULE_ID = :moduleId AND CRF_ID = :crfId";
                                cmd.Parameters.Add("moduleId", moduleId);
                                cmd.Parameters.Add("crfId", crfId);
                                cmd.ExecuteNonQuery();

                                // 2. Update QA DEVELOPERS (Where the FAIL result lived)
                                cmd.CommandText = @"UPDATE MAAF_INT_CRF_QADEVELOPERS 
                                          SET STATUS = 0, QA_RESULT = 'OPEN' 
                                          WHERE MODULE_ID = :moduleId AND CRF_ID = :crfId";
                                cmd.ExecuteNonQuery();

                                // 3. Update CRF_CREATION 
                                // IMPORTANT: Changed from 5 to 1. This removes it from "Assign Module for QA"
                                cmd.CommandText = @"UPDATE MAAF_INT_CRF_CREATION 
                                          SET STATUS = 1 
                                          WHERE CRF_ID = :crfId";
                                cmd.ExecuteNonQuery();

                                // 4. Update CRF_ASSIGN (Developer's main task list)
                                // IMPORTANT: Changed from 5 to 0. This makes it show in "AssignedPendingCRF"
                                cmd.CommandText = @"UPDATE MAAF_INT_CRF_ASSIGN 
                                          SET STATUS = 0 
                                          WHERE CRF_ID = :crfId";
                                cmd.ExecuteNonQuery();

                                // 5. Update MASTER TABLE
                                // Move back to a development status (e.g., 16 or 19) 
                                // so it doesn't show in any QA-ready lists
                                cmd.CommandText = @"UPDATE MAAF_INT_CRF_MASTERTBL 
                                          SET STATUS = 16 
                                          WHERE MODULE_ID = :moduleId";
                                cmd.ExecuteNonQuery();

                                trans.Commit();
                                return Json(new { success = true, message = "Successfully moved back to Developer Pending list." });
                            }
                        }
                        catch (Exception ex)
                        {
                            trans.Rollback();
                            return Json(new { success = false, message = "Database Error: " + ex.Message });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Connection Error: " + ex.Message });
            }
        }

       

        [HttpPost]
        public ActionResult SubmitCRFAssign(CRFAssignPayload payload)
        {
            // Validate CRF ID
            if (!int.TryParse(payload.crf_id?.ToString(), out int crfId))
            {
                TempData["ErrorMessage"] = "Invalid CRF ID.";
                return RedirectToAction("CRFAssign");
            }

            // Validate session
            if (Session["user_id"] == null)
            {
                TempData["ErrorMessage"] = "Session expired. Please login again.";
                return RedirectToAction("Login", "Home");
            }

            if (payload.Tasks == null || !payload.Tasks.Any())
            {
                TempData["ErrorMessage"] = "No tasks provided for assignment.";
                return RedirectToAction("CRFAssign", new { crfId = crfId });
            }

            int assignedBy = Convert.ToInt32(Session["user_id"]);

            try
            {
                MaafinDBHelper mdh = new MaafinDBHelper();
                mdh.Connection();
                string constr = mdh.conStr1;

                using (OracleConnection con = new OracleConnection(constr))
                {
                    con.Open();
                    using (var transaction = con.BeginTransaction())
                    {
                        try
                        {
                            // 1. Insert tasks
                            foreach (var task in payload.Tasks)
                            {
                                using (var cmd = con.CreateCommand())
                                {
                                    cmd.Transaction = transaction;
                                    cmd.CommandText = @"
                                INSERT INTO MAAF_INT_CRF_ASSIGN 
                                    (TASK_ID, CRF_ID, TASK_TITLE, START_DATE, END_DATE, DESCRIPTION, MAN_HOURS, ASSIGN_DATE, ASSIGNED_BY, STATUS) 
                                VALUES 
                                    (TASK_ID.NEXTVAL, :crf_id, :TASK_TITLE, :START_DATE, :END_DATE, :DESCRIPTION, :MAN_HOURS, SYSDATE, :ASSIGNED_BY, :STATUS)";

                                    cmd.Parameters.Add("crf_id", OracleDbType.Int32).Value = crfId;
                                    cmd.Parameters.Add("TASK_TITLE", OracleDbType.Varchar2).Value = task.TASK_TITLE ?? "";
                                    cmd.Parameters.Add("START_DATE", OracleDbType.Date).Value = (object)task.START_DATE ?? DBNull.Value;
                                    cmd.Parameters.Add("END_DATE", OracleDbType.Date).Value = (object)task.END_DATE ?? DBNull.Value;
                                    cmd.Parameters.Add("DESCRIPTION", OracleDbType.Varchar2).Value = task.TASK_DESCRIPTION ?? "";
                                    cmd.Parameters.Add("MAN_HOURS", OracleDbType.Decimal).Value = task.TASK_MANHOURS;
                                    cmd.Parameters.Add("ASSIGNED_BY", OracleDbType.Int32).Value = assignedBy;
                                    cmd.Parameters.Add("STATUS", OracleDbType.Int32).Value = 0;

                                    cmd.ExecuteNonQuery();
                                }
                            }

                            // 2. Insert test summaries
                            if (payload.TestSummaries != null && payload.TestSummaries.Any())
                            {
                                foreach (var summary in payload.TestSummaries)
                                {
                                    using (var cmd = con.CreateCommand())
                                    {
                                        cmd.Transaction = transaction;
                                        cmd.CommandText = @"
                                    INSERT INTO MAAF_INT_CRF_TESTSUMMARY
                                        (TEST_ID, MODULE_ID, CRF_ID, TEST_CASE, EXPECTED_RESULT) 
                                    VALUES 
                                        (seq_test_id.NEXTVAL, :MODULE_ID, :CRF_ID, :TEST_CASE, :EXPECTED_RESULT)";

                                        cmd.Parameters.Add("MODULE_ID", OracleDbType.Int32).Value = payload.module_id;
                                        cmd.Parameters.Add("CRF_ID", OracleDbType.Int32).Value = crfId;
                                        cmd.Parameters.Add("TEST_CASE", OracleDbType.Varchar2).Value = summary.TestCase ?? "";
                                        cmd.Parameters.Add("EXPECTED_RESULT", OracleDbType.Varchar2).Value = summary.ExpectedResult ?? "";

                                        cmd.ExecuteNonQuery();
                                    }
                                }
                            }

                            // 3. Update status in CRF_CREATION (Status = 1)
                            using (var cmdUpdate = con.CreateCommand())
                            {
                                cmdUpdate.Transaction = transaction;
                                cmdUpdate.CommandText = @"
                            UPDATE MAAF_INT_CRF_CREATION 
                            SET STATUS = 1 
                            WHERE CRF_ID = :crf_id";

                                cmdUpdate.Parameters.Add("crf_id", OracleDbType.Int32).Value = crfId;
                                cmdUpdate.ExecuteNonQuery();
                            }

                            // 4. Fetch MODULE_ID from CRF_CREATION using CRF_ID
                            int moduleId;
                            using (var cmdFetchModule = con.CreateCommand())
                            {
                                cmdFetchModule.Transaction = transaction;
                                cmdFetchModule.CommandText = @"
                            SELECT MODULE_ID 
                            FROM MAAF_INT_CRF_CREATION 
                            WHERE CRF_ID = :crf_id";

                                cmdFetchModule.Parameters.Add("crf_id", OracleDbType.Int32).Value = crfId;
                                var result = cmdFetchModule.ExecuteScalar();

                                if (result == null)
                                    throw new Exception("MODULE_ID not found for the given CRF_ID.");

                                moduleId = Convert.ToInt32(result);
                            }

                            // 5. Update status in MAAF_INT_CRF_MASTERTBL (Status = 16)
                            using (var cmdUpdateMaster = con.CreateCommand())
                            {
                                cmdUpdateMaster.Transaction = transaction;
                                cmdUpdateMaster.CommandText = @"
                            UPDATE MAAF_INT_CRF_MASTERTBL
                            SET STATUS = 16 
                            WHERE MODULE_ID = :module_id";

                                cmdUpdateMaster.Parameters.Add("module_id", OracleDbType.Int32).Value = moduleId;
                                int rowsAffected = cmdUpdateMaster.ExecuteNonQuery();

                                if (rowsAffected == 0)
                                    throw new Exception("No rows updated in MAAF_INT_CRF_MASTERTBL. Possibly invalid MODULE_ID.");
                            }

                            transaction.Commit();
                        }
                        catch (Exception ex)
                        {
                            transaction.Rollback();
                            TempData["ErrorMessage"] = "Transaction failed: " + ex.Message;
                            return RedirectToAction("CRFAssign", new { crfId = crfId });
                        }
                    }
                }

                TempData["SuccessMessage"] = "Tasks and test cases assigned successfully.";
                return RedirectToAction("CRFAssign", new { crfId = crfId });
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Error occurred while assigning tasks: " + ex.Message;
                return RedirectToAction("CRFAssign", new { crfId = crfId });
            }
        }




        [HttpGet]
        public ActionResult AssignedCRFDetails()
        {
            List<AssignCRF> taskList = new List<AssignCRF>();

            try
            {
                MaafinDBHelper mdh = new MaafinDBHelper();
                mdh.Connection();
                string constr = mdh.conStr1;

                using (OracleConnection con = new OracleConnection(constr))
                {
                    con.Open();

                    using (var cmd = con.CreateCommand())
                    {
                        cmd.BindByName = true;
                        cmd.CommandText = @"
                    SELECT 
                        A.TASK_ID,
                        A.crf_id,
                        A.TASK_TITLE,
                        A.START_DATE,
                        A.END_DATE,
                        A.DESCRIPTION,
                        A.MAN_HOURS,
                        A.ASSIGN_DATE,
                        A.ASSIGNED_BY,
                        A.STATUS,
                        C.ASS_CRF_TITLE,
                        C.DEVELOPER,
                        dev_emp.emp_name AS DEVELOPER_NAME,
                        M.STATUS
                    FROM 
                        MAAF_INT_CRF_ASSIGN A
                    LEFT JOIN 
                        MAAF_INT_CRF_CREATION C ON A.crf_id = C.crf_id
                    LEFT JOIN
                        MAAF_INT_CRF_MASTERTBL M ON C.module_id = M.module_id
                    LEFT JOIN
                        EMPLOYEE_MASTER dev_emp ON C.DEVELOPER = dev_emp.emp_code
                    WHERE
                        A.STATUS IN (0, 1, 2, 3, 4)
                    ORDER BY 
                        A.ASSIGN_DATE DESC";

                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                taskList.Add(new AssignCRF
                                {
                                    TASK_ID = reader["TASK_ID"] == DBNull.Value ? 0 : Convert.ToInt32(reader["TASK_ID"]),
                                    crf_id = Convert.ToString(reader["crf_id"]),
                                    TASK_TITLE = Convert.ToString(reader["TASK_TITLE"]),
                                    START_DATE = reader["START_DATE"] == DBNull.Value ? DateTime.MinValue : Convert.ToDateTime(reader["START_DATE"]),
                                    END_DATE = reader["END_DATE"] == DBNull.Value ? DateTime.MinValue : Convert.ToDateTime(reader["END_DATE"]),
                                    TASK_DESCRIPTION = Convert.ToString(reader["DESCRIPTION"]),
                                    TASK_MANHOURS = Convert.ToString(reader["MAN_HOURS"]),
                                    ASSIGN_DATE = reader["ASSIGN_DATE"] == DBNull.Value ? DateTime.MinValue : Convert.ToDateTime(reader["ASSIGN_DATE"]),
                                    ASSIGNED_BY = Convert.ToString(reader["ASSIGNED_BY"]),
                                    TASK_STATUS = Convert.ToString(reader["STATUS"]),
                                    ASS_CRF_TITLE = Convert.ToString(reader["ASS_CRF_TITLE"]),
                                    DEVELOPER_NAME = Convert.ToString(reader["DEVELOPER_NAME"]),
                                    STATUS = reader["STATUS"] == DBNull.Value ? 0 : Convert.ToInt32(reader["STATUS"])
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                return Content("Error: " + ex.Message);
            }

            return View("AssignedCRFDetails", taskList); // Make sure your partial view accepts List<CRFAssignModel>
        }


       

        [HttpGet]
        public ActionResult CompletedCRFDetails()
        {
            List<AssignCRF> taskList = new List<AssignCRF>();
            List<SelectBrsTitle> developerList = new List<SelectBrsTitle>();

            try
            {
                MaafinDBHelper mdh = new MaafinDBHelper();
                mdh.Connection();
                string constr = mdh.conStr1;

                // ✅ Get current Techlead ID from Session to exclude from lists
                string currentTechleadId = Session["user_id"]?.ToString() ?? "";

                using (OracleConnection con = new OracleConnection(constr))
                {
                    con.Open();

                    // 🔹 Get All Developers List (Excluding Techlead Post IDs and current Techlead)
                    // Added currentTechleadId filter to the WHERE clause
                    string devQuery = @"SELECT m.emp_code, m.emp_name 
                                FROM employee_master m 
                                WHERE m.department_id = 738 
                                  AND m.status_id = 1 
                                  AND m.post_id NOT IN (975, 520) 
                                  AND m.emp_code != :techId"; // ✅ Exclude current Techlead

                    using (OracleCommand devCmd = new OracleCommand(devQuery, con))
                    {
                        devCmd.Parameters.Add(new OracleParameter("techId", currentTechleadId));
                        using (OracleDataReader devReader = devCmd.ExecuteReader())
                        {
                            while (devReader.Read())
                            {
                                developerList.Add(new SelectBrsTitle
                                {
                                    Value = devReader["emp_code"].ToString(),
                                    Text = devReader["emp_name"].ToString()
                                });
                            }
                        }
                    }

                    // 🔹 Get Completed CRF Tasks (Excluding those handled by Techleads)
                    using (var cmd = con.CreateCommand())
                    {
                        cmd.BindByName = true;
                        cmd.CommandText = @"
            SELECT 
                A.TASK_ID,
                A.crf_id,
                A.TASK_TITLE,
                A.START_DATE,
                A.END_DATE,
                A.DESCRIPTION,
                A.MAN_HOURS,
                A.ASSIGN_DATE,
                A.ASSIGNED_BY,
                A.STATUS AS TASK_STATUS_VAL,
                C.ASS_CRF_TITLE,
                C.DEVELOPER, 
                C.module_id,
                M.modulename,
                C.qa_start AS Expec_QAstart,
                C.qa_end AS Expec_QAend,
                C.target_date AS Mod_targetDate,
                dev_emp.emp_name AS DEVELOPER_NAME,
                M.STATUS AS MASTER_STATUS
            FROM 
                MAAF_INT_CRF_ASSIGN A
            LEFT JOIN 
                MAAF_INT_CRF_CREATION C ON A.crf_id = C.crf_id
            LEFT JOIN
                MAAF_INT_CRF_MASTERTBL M ON C.module_id = M.module_id
            LEFT JOIN
                EMPLOYEE_MASTER dev_emp ON C.DEVELOPER = dev_emp.emp_code
            WHERE 
                A.STATUS = 4
                AND dev_emp.post_id NOT IN (975, 520) -- ✅ Exclude Techlead tasks from list
            ORDER BY 
                A.ASSIGN_DATE DESC";

                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                taskList.Add(new AssignCRF
                                {
                                    TASK_ID = reader["TASK_ID"] == DBNull.Value ? 0 : Convert.ToInt32(reader["TASK_ID"]),
                                    crf_id = Convert.ToString(reader["crf_id"]),
                                    TASK_TITLE = Convert.ToString(reader["TASK_TITLE"]),
                                    START_DATE = reader["START_DATE"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["START_DATE"]),
                                    END_DATE = reader["END_DATE"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["END_DATE"]),
                                    TASK_DESCRIPTION = Convert.ToString(reader["DESCRIPTION"]),
                                    TASK_MANHOURS = Convert.ToString(reader["MAN_HOURS"]),
                                    ASSIGN_DATE = reader["ASSIGN_DATE"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["ASSIGN_DATE"]),
                                    ASSIGNED_BY = Convert.ToString(reader["ASSIGNED_BY"]),
                                    TASK_STATUS = Convert.ToString(reader["TASK_STATUS_VAL"]),
                                    ASS_CRF_TITLE = Convert.ToString(reader["ASS_CRF_TITLE"]),
                                    module_id = Convert.ToString(reader["module_id"]),
                                    Module_Title = Convert.ToString(reader["modulename"]),
                                    EXPE_QASTART = reader["Expec_QAstart"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["Expec_QAstart"]),
                                    EXPE_QAEND = reader["Expec_QAend"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["Expec_QAend"]),
                                    MOD_TARGETDATE = reader["Mod_targetDate"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["Mod_targetDate"]),
                                    DEVELOPER_NAME = reader["DEVELOPER_NAME"] == DBNull.Value ? "Not Assigned" : Convert.ToString(reader["DEVELOPER_NAME"]),
                                    DEVELOPER = Convert.ToString(reader["DEVELOPER"]),
                                    STATUS = reader["MASTER_STATUS"] == DBNull.Value ? 0 : Convert.ToInt32(reader["MASTER_STATUS"]),

                                    // ✅ Pass the filtered list to the view
                                    DeveloperList = developerList
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                return Content("Error: " + ex.Message);
            }

            return View("CompletedCRFDetails", taskList);
        }

        //[HttpPost]
        //public ActionResult VerifyModuleCRF(int moduleId, FormCollection form)
        //{
        //    try
        //    {
        //        MaafinDBHelper mdh = new MaafinDBHelper();
        //        mdh.Connection();
        //        string constr = mdh.conStr1;

        //        using (var conn = new OracleConnection(constr))
        //        {
        //            conn.Open();
        //            using (var transaction = conn.BeginTransaction())
        //            {
        //                try
        //                {
        //                    // 1️⃣ Check CRF IDs for module
        //                    var crfCmd = new OracleCommand(
        //                        "SELECT CRF_ID FROM MAAF_INT_CRF_CREATION WHERE MODULE_ID = :ModuleId", conn);
        //                    crfCmd.Parameters.Add(":ModuleId", moduleId);
        //                    crfCmd.Transaction = transaction;

        //                    var crfIdsFromDb = new List<int>();
        //                    using (var reader = crfCmd.ExecuteReader())
        //                    {
        //                        while (reader.Read())
        //                        {
        //                            crfIdsFromDb.Add(Convert.ToInt32(reader["CRF_ID"]));
        //                        }
        //                    }

        //                    if (crfIdsFromDb.Count == 0)
        //                    {
        //                        TempData["Error"] = "No CRF records found for this module.";
        //                        return RedirectToAction("CompletedCRFDetails");
        //                    }

        //                    // 2️⃣ Check developer(s) with STATUS = 0
        //                    var devCmd = new OracleCommand(@"
        //                SELECT DISTINCT E.EMP_NAME
        //                FROM MAAF_INT_CRF_CREATION C
        //                JOIN EMPLOYEE_MASTER E ON C.DEVELOPER = E.EMP_CODE
        //                WHERE C.MODULE_ID = :ModuleId AND C.STATUS = 0", conn);
        //                    devCmd.Parameters.Add(":ModuleId", moduleId);
        //                    devCmd.Transaction = transaction;

        //                    var devNames = new List<string>();
        //                    using (var reader = devCmd.ExecuteReader())
        //                    {
        //                        while (reader.Read())
        //                        {
        //                            devNames.Add(reader["EMP_NAME"].ToString());
        //                        }
        //                    }

        //                    if (devNames.Count > 0)
        //                    {
        //                        TempData["Error"] = "Some developers still have CRFs in 'Created' status. (" + string.Join(", ", devNames) + ")";
        //                        return RedirectToAction("CompletedCRFDetails");
        //                    }

        //                    // 3️⃣ Check pending tasks (STATUS != 4)
        //                    var taskCmd = new OracleCommand(@"
        //                SELECT DISTINCT E.EMP_NAME, A.TASK_ID, A.TASK_TITLE
        //                FROM MAAF_INT_CRF_ASSIGN A
        //                JOIN MAAF_INT_CRF_CREATION C ON A.CRF_ID = C.CRF_ID
        //                JOIN EMPLOYEE_MASTER E ON C.DEVELOPER = E.EMP_CODE
        //                WHERE C.MODULE_ID = :ModuleId AND A.STATUS != 4", conn);
        //                    taskCmd.Parameters.Add(":ModuleId", moduleId);
        //                    taskCmd.Transaction = transaction;

        //                    var pendingTasks = new List<string>();
        //                    using (var reader = taskCmd.ExecuteReader())
        //                    {
        //                        while (reader.Read())
        //                        {
        //                            string emp = reader["EMP_NAME"].ToString();
        //                            string task = reader["TASK_TITLE"].ToString();
        //                            pendingTasks.Add($"{emp} - {task}");
        //                        }
        //                    }

        //                    if (pendingTasks.Count > 0)
        //                    {
        //                        TempData["Error"] = "Pending tasks exist that are not yet completed: " + string.Join("; ", pendingTasks);
        //                        return RedirectToAction("CompletedCRFDetails");
        //                    }

        //                    // ✅ Collect values from form (arrays)
        //                    var crfIds = form.GetValues("CRF_ID");
        //                    var testers = form.GetValues("QA_Assign_To");
        //                    var startDates = form.GetValues("QA_StartDate");
        //                    var endDates = form.GetValues("QA_EndDate");
        //                    var descriptions = form.GetValues("QA_Description");
        //                    var remarks = form.GetValues("QA_Remarks");

        //                    // Logged-in user (assign by)
        //                    int assignByUserId = Convert.ToInt32(Session["user_id"]);

        //                    // ✅ Insert QA details
        //                    for (int i = 0; i < crfIds.Length; i++)
        //                    {
        //                        string insertQuery = @"
        //                    INSERT INTO MAAF_INT_CRF_QADETAILS
        //                    (MODULE_ID, CRF_ID, QA_STARTDATE, QA_ENDDATE, 
        //                     QA_ASSIGN_TO, QA_ASSIGNEDDATE, QA_ASSIGN_BY, 
        //                     QA_REMARKS, QA_DESCRIPTION, STATUS)
        //                    VALUES (:1, :2, :3, :4, :5, :6, :7, :8, :9, :10)";

        //                        using (var cmd = new OracleCommand(insertQuery, conn))
        //                        {
        //                            cmd.BindByName = false;
        //                            cmd.Transaction = transaction;

        //                            cmd.Parameters.Add(new OracleParameter { Value = moduleId });
        //                            cmd.Parameters.Add(new OracleParameter { Value = crfIds[i] });

        //                            DateTime qaStart = DateTime.ParseExact(startDates[i], "yyyy-MM-dd", CultureInfo.InvariantCulture);
        //                            DateTime qaEnd = DateTime.ParseExact(endDates[i], "yyyy-MM-dd", CultureInfo.InvariantCulture);
        //                            cmd.Parameters.Add(new OracleParameter { OracleDbType = OracleDbType.Date, Value = qaStart });
        //                            cmd.Parameters.Add(new OracleParameter { OracleDbType = OracleDbType.Date, Value = qaEnd });
        //                            cmd.Parameters.Add(new OracleParameter { Value = testers[i] });
        //                            cmd.Parameters.Add(new OracleParameter { OracleDbType = OracleDbType.Date, Value = DateTime.Now });
        //                            cmd.Parameters.Add(new OracleParameter { OracleDbType = OracleDbType.Int32, Value = assignByUserId });
        //                            cmd.Parameters.Add(new OracleParameter { Value = remarks[i] });
        //                            cmd.Parameters.Add(new OracleParameter { Value = descriptions[i] });

        //                            cmd.Parameters.Add(new OracleParameter { OracleDbType = OracleDbType.Int32, Value = 0 });

        //                            cmd.ExecuteNonQuery();
        //                        }
        //                    }

        //                    // ✅ Step 5: Update statuses
        //                    using (var updateCreation = new OracleCommand(@"
        //                UPDATE MAAF_INT_CRF_CREATION 
        //                SET STATUS = 5 
        //                WHERE MODULE_ID = :ModuleId", conn))
        //                    {
        //                        updateCreation.Parameters.Add(":ModuleId", moduleId);
        //                        updateCreation.Transaction = transaction;
        //                        updateCreation.ExecuteNonQuery();
        //                    }

        //                    using (var updateAssign = new OracleCommand(@"
        //                UPDATE MAAF_INT_CRF_ASSIGN 
        //                SET STATUS = 5 
        //                WHERE CRF_ID IN (
        //                    SELECT CRF_ID 
        //                    FROM MAAF_INT_CRF_CREATION 
        //                    WHERE MODULE_ID = :ModuleId
        //                )", conn))
        //                    {
        //                        updateAssign.Parameters.Add(":ModuleId", moduleId);
        //                        updateAssign.Transaction = transaction;
        //                        updateAssign.ExecuteNonQuery();
        //                    }

        //                    using (var updateMaster = new OracleCommand(@"
        //                UPDATE MAAF_INT_CRF_MASTERTBL
        //                SET STATUS = 21
        //                WHERE MODULE_ID = :ModuleId", conn))
        //                    {
        //                        updateMaster.Parameters.Add(":ModuleId", moduleId);
        //                        updateMaster.Transaction = transaction;
        //                        updateMaster.ExecuteNonQuery();
        //                    }

        //                    transaction.Commit();
        //                }
        //                catch
        //                {
        //                    transaction.Rollback();
        //                    throw;
        //                }
        //            }
        //        }

        //        TempData["Success"] = "QA details have been successfully saved, and statuses updated.";
        //        return RedirectToAction("CompletedCRFDetails");
        //    }
        //    catch (Exception ex)
        //    {
        //        TempData["Error"] = "Error saving QA details: " + ex.Message;
        //        return RedirectToAction("CompletedCRFDetails");
        //    }
        //}
        [HttpPost]
        public ActionResult VerifyModuleCRF(int moduleId, FormCollection form)
        {
            try
            {
                MaafinDBHelper mdh = new MaafinDBHelper();
                mdh.Connection();
                string constr = mdh.conStr1;

                using (var conn = new OracleConnection(constr))
                {
                    conn.Open();
                    using (var transaction = conn.BeginTransaction())
                    {
                        try
                        {
                            // 1️⃣ Check CRF IDs for module
                            var crfCmd = new OracleCommand(
                                "SELECT CRF_ID FROM MAAF_INT_CRF_CREATION WHERE MODULE_ID = :ModuleId", conn);
                            crfCmd.Parameters.Add(":ModuleId", moduleId);
                            crfCmd.Transaction = transaction;

                            var crfIdsFromDb = new List<int>();
                            using (var reader = crfCmd.ExecuteReader())
                            {
                                while (reader.Read())
                                {
                                    crfIdsFromDb.Add(Convert.ToInt32(reader["CRF_ID"]));
                                }
                            }

                            if (crfIdsFromDb.Count == 0)
                            {
                                TempData["Error"] = "No CRF records found for this module.";
                                return RedirectToAction("CompletedCRFDetails");
                            }

                            // 2️⃣ Check developer(s) with STATUS = 0
                            var devCmd = new OracleCommand(@"
                        SELECT DISTINCT E.EMP_NAME
                        FROM MAAF_INT_CRF_CREATION C
                        JOIN EMPLOYEE_MASTER E ON C.DEVELOPER = E.EMP_CODE
                        WHERE C.MODULE_ID = :ModuleId AND C.STATUS = 0", conn);
                            devCmd.Parameters.Add(":ModuleId", moduleId);
                            devCmd.Transaction = transaction;

                            var devNames = new List<string>();
                            using (var reader = devCmd.ExecuteReader())
                            {
                                while (reader.Read())
                                {
                                    devNames.Add(reader["EMP_NAME"].ToString());
                                }
                            }

                            if (devNames.Count > 0)
                            {
                                TempData["Error"] = "Some developers still have CRFs in 'Created' status. (" + string.Join(", ", devNames) + ")";
                                return RedirectToAction("CompletedCRFDetails");
                            }

                            // 3️⃣ Check pending tasks (STATUS != 4)
                            var taskCmd = new OracleCommand(@"
                        SELECT DISTINCT E.EMP_NAME, A.TASK_ID, A.TASK_TITLE
                        FROM MAAF_INT_CRF_ASSIGN A
                        JOIN MAAF_INT_CRF_CREATION C ON A.CRF_ID = C.CRF_ID
                        JOIN EMPLOYEE_MASTER E ON C.DEVELOPER = E.EMP_CODE
                        WHERE C.MODULE_ID = :ModuleId AND A.STATUS != 4", conn);
                            taskCmd.Parameters.Add(":ModuleId", moduleId);
                            taskCmd.Transaction = transaction;

                            var pendingTasks = new List<string>();
                            using (var reader = taskCmd.ExecuteReader())
                            {
                                while (reader.Read())
                                {
                                    string emp = reader["EMP_NAME"].ToString();
                                    string task = reader["TASK_TITLE"].ToString();
                                    pendingTasks.Add($"{emp} - {task}");
                                }
                            }

                            if (pendingTasks.Count > 0)
                            {
                                TempData["Error"] = "Pending tasks exist that are not yet completed: " + string.Join("; ", pendingTasks);
                                return RedirectToAction("CompletedCRFDetails");
                            }

                            // ✅ Collect values from form (arrays)
                            var crfIds = form.GetValues("CRF_ID");
                            var testers = form.GetValues("QA_Assign_To");
                            var startDates = form.GetValues("QA_StartDate");
                            var endDates = form.GetValues("QA_EndDate");
                            var descriptions = form.GetValues("QA_Description");
                            var remarks = form.GetValues("QA_Remarks");

                            int assignByUserId = Convert.ToInt32(Session["user_id"]);

                            // ✅ Insert QA details
                            for (int i = 0; i < crfIds.Length; i++)
                            {
                                int currentCrfId = Convert.ToInt32(crfIds[i]);
                                string selectedTester = testers[i];

                                // 🔒 NEW CHECK: Get developer of this CRF
                                string getDevSql = @"SELECT DEVELOPER FROM MAAF_INT_CRF_CREATION WHERE CRF_ID = :crfId";
                                string developerOfCrf = null;

                                using (var devCheckCmd = new OracleCommand(getDevSql, conn))
                                {
                                    devCheckCmd.Transaction = transaction;
                                    devCheckCmd.Parameters.Add(":crfId", currentCrfId);
                                    var result = devCheckCmd.ExecuteScalar();
                                    developerOfCrf = result?.ToString();
                                }

                                // 🚫 BLOCK: Developer cannot be tester of same CRF
                                if (!string.IsNullOrEmpty(developerOfCrf) && developerOfCrf == selectedTester)
                                {
                                    transaction.Rollback();
                                    TempData["Error"] = "Developer cannot be assigned as tester for the same CRF.";
                                    return RedirectToAction("CompletedCRFDetails");
                                }

                                // ✅ Continue existing insert
                                string insertQuery = @"
                            INSERT INTO MAAF_INT_CRF_QADETAILS
                            (MODULE_ID, CRF_ID, QA_STARTDATE, QA_ENDDATE, 
                             QA_ASSIGN_TO, QA_ASSIGNEDDATE, QA_ASSIGN_BY, 
                             QA_REMARKS, QA_DESCRIPTION, STATUS)
                            VALUES (:1, :2, :3, :4, :5, :6, :7, :8, :9, :10)";

                                using (var cmd = new OracleCommand(insertQuery, conn))
                                {
                                    cmd.BindByName = false;
                                    cmd.Transaction = transaction;

                                    cmd.Parameters.Add(new OracleParameter { Value = moduleId });
                                    cmd.Parameters.Add(new OracleParameter { Value = currentCrfId });

                                    DateTime qaStart = DateTime.ParseExact(startDates[i], "yyyy-MM-dd", CultureInfo.InvariantCulture);
                                    DateTime qaEnd = DateTime.ParseExact(endDates[i], "yyyy-MM-dd", CultureInfo.InvariantCulture);

                                    cmd.Parameters.Add(new OracleParameter { OracleDbType = OracleDbType.Date, Value = qaStart });
                                    cmd.Parameters.Add(new OracleParameter { OracleDbType = OracleDbType.Date, Value = qaEnd });
                                    cmd.Parameters.Add(new OracleParameter { Value = selectedTester });
                                    cmd.Parameters.Add(new OracleParameter { OracleDbType = OracleDbType.Date, Value = DateTime.Now });
                                    cmd.Parameters.Add(new OracleParameter { OracleDbType = OracleDbType.Int32, Value = assignByUserId });
                                    cmd.Parameters.Add(new OracleParameter { Value = remarks[i] });
                                    cmd.Parameters.Add(new OracleParameter { Value = descriptions[i] });
                                    cmd.Parameters.Add(new OracleParameter { OracleDbType = OracleDbType.Int32, Value = 0 });

                                    cmd.ExecuteNonQuery();
                                }
                            }

                            // ✅ Existing status updates (unchanged)
                            using (var updateCreation = new OracleCommand(@"
                        UPDATE MAAF_INT_CRF_CREATION 
                        SET STATUS = 5 
                        WHERE MODULE_ID = :ModuleId", conn))
                            {
                                updateCreation.Parameters.Add(":ModuleId", moduleId);
                                updateCreation.Transaction = transaction;
                                updateCreation.ExecuteNonQuery();
                            }

                            using (var updateAssign = new OracleCommand(@"
                        UPDATE MAAF_INT_CRF_ASSIGN 
                        SET STATUS = 5 
                        WHERE CRF_ID IN (
                            SELECT CRF_ID 
                            FROM MAAF_INT_CRF_CREATION 
                            WHERE MODULE_ID = :ModuleId
                        )", conn))
                            {
                                updateAssign.Parameters.Add(":ModuleId", moduleId);
                                updateAssign.Transaction = transaction;
                                updateAssign.ExecuteNonQuery();
                            }

                            using (var updateMaster = new OracleCommand(@"
                        UPDATE MAAF_INT_CRF_MASTERTBL
                        SET STATUS = 21
                        WHERE MODULE_ID = :ModuleId", conn))
                            {
                                updateMaster.Parameters.Add(":ModuleId", moduleId);
                                updateMaster.Transaction = transaction;
                                updateMaster.ExecuteNonQuery();
                            }

                            transaction.Commit();
                        }
                        catch
                        {
                            transaction.Rollback();
                            throw;
                        }
                    }
                }

                TempData["Success"] = "QA details have been successfully saved, and statuses updated.";
                return RedirectToAction("CompletedCRFDetails");
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Error saving QA details: " + ex.Message;
                return RedirectToAction("CompletedCRFDetails");
            }
        }



        [HttpGet]
        public ActionResult AssignModuleForQA()
        {
            List<AssignCRF> taskList = new List<AssignCRF>();
            List<SelectBrsTitle> developerList = new List<SelectBrsTitle>();

            try
            {
                MaafinDBHelper mdh = new MaafinDBHelper();
                mdh.Connection();
                string constr = mdh.conStr1;

                using (OracleConnection con = new OracleConnection(constr))
                {
                    con.Open();

                    // 1. Fetch Developers from Department 738
                    string devQuery = @"
                    SELECT m.emp_code, m.emp_name, m.post_id FROM employee_master m 
                    WHERE m.department_id = 738 AND m.status_id = 1 AND m.post_id != 975";

                    using (OracleCommand devCmd = new OracleCommand(devQuery, con))
                    using (OracleDataReader devReader = devCmd.ExecuteReader())
                    {
                        while (devReader.Read())
                        {
                            developerList.Add(new SelectBrsTitle
                            {
                                Value = devReader["emp_code"].ToString(),
                                Text = devReader["emp_name"].ToString()
                            });
                        }
                    }

                    // 2. Fetch Assigned Tasks for QA
                    using (OracleCommand cmd = con.CreateCommand())
                    {
                        cmd.BindByName = true;
                        cmd.CommandText = @"
                    SELECT 
                        A.TASK_ID,
                        A.crf_id,
                        A.TASK_TITLE,
                        A.START_DATE,
                        A.END_DATE,
                        A.DESCRIPTION,
                        A.MAN_HOURS,
                        A.ASSIGN_DATE,
                        A.ASSIGNED_BY,
                        assigner_emp.emp_name AS ASSIGNED_BY_NAME, 
                        A.STATUS,
                        C.ASS_CRF_TITLE,
                        C.DEVELOPER,
                        C.module_id,
                        C.module_title,
                        C.Status AS CRFstatus,
                        dev_emp.emp_name AS DEVELOPER_NAME,
                        M.STATUS
                    FROM 
                        MAAF_INT_CRF_ASSIGN A
                    LEFT JOIN 
                        MAAF_INT_CRF_CREATION C ON A.crf_id = C.crf_id
                    LEFT JOIN
                        MAAF_INT_CRF_MASTERTBL M ON C.module_id = M.module_id
                    LEFT JOIN
                        EMPLOYEE_MASTER dev_emp ON C.DEVELOPER = dev_emp.emp_code
                    LEFT JOIN 
                        EMPLOYEE_MASTER assigner_emp ON A.ASSIGNED_BY = assigner_emp.emp_code 
                    WHERE 
                        A.STATUS = 5 AND C.STATUS = 5
                    ORDER BY 
                        A.ASSIGN_DATE DESC";

                        using (OracleDataReader reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                taskList.Add(new AssignCRF
                                {
                                    TASK_ID = reader["TASK_ID"] == DBNull.Value ? 0 : Convert.ToInt32(reader["TASK_ID"]),
                                    crf_id = Convert.ToString(reader["crf_id"]),
                                    TASK_TITLE = Convert.ToString(reader["TASK_TITLE"]),
                                    START_DATE = reader["START_DATE"] == DBNull.Value ? DateTime.MinValue : Convert.ToDateTime(reader["START_DATE"]),
                                    END_DATE = reader["END_DATE"] == DBNull.Value ? DateTime.MinValue : Convert.ToDateTime(reader["END_DATE"]),
                                    TASK_DESCRIPTION = Convert.ToString(reader["DESCRIPTION"]),
                                    TASK_MANHOURS = Convert.ToString(reader["MAN_HOURS"]),
                                    ASSIGN_DATE = reader["ASSIGN_DATE"] == DBNull.Value ? DateTime.MinValue : Convert.ToDateTime(reader["ASSIGN_DATE"]),
                                    ASSIGNED_BY = Convert.ToString(reader["ASSIGNED_BY"]),
                                    ASSIGNED_BY_NAME = Convert.ToString(reader["ASSIGNED_BY_NAME"]),
                                    TASK_STATUS = Convert.ToString(reader["STATUS"]),
                                    ASS_CRF_TITLE = Convert.ToString(reader["ASS_CRF_TITLE"]),
                                    module_id = Convert.ToString(reader["module_id"]),
                                    Module_Title = Convert.ToString(reader["module_title"]),
                                    DEVELOPER_NAME = Convert.ToString(reader["DEVELOPER_NAME"]),
                                    CRF_STATUS = reader["CRFstatus"] == DBNull.Value ? 0 : Convert.ToInt32(reader["CRFstatus"]),
                                    STATUS = reader["STATUS"] == DBNull.Value ? 0 : Convert.ToInt32(reader["STATUS"])
                                });
                            }
                        }
                    }

                    con.Close();
                }

                ViewBag.DeveloperList = developerList;
                return View("AssignModuleForQA", taskList);
            }
            catch (Exception ex)
            {
                return Content("Error: " + ex.Message);
            }
        }

        [HttpGet]
        public ActionResult CompletedQAListTechlead()
        {
            List<QADetailDto> CompletedQAList = new List<QADetailDto>();

            try
            {
                MaafinDBHelper mdh = new MaafinDBHelper();
                mdh.Connection();
                string constr = mdh.conStr1;

                using (OracleConnection con = new OracleConnection(constr))
                {
                    con.Open();

                    using (var cmd = con.CreateCommand())
                    {
                        cmd.BindByName = true;
                        cmd.CommandText = @"
                SELECT
                    M.module_id,
                    C.crf_id,
                    M.MODULENAME AS MODULENAME,
                    C.ASS_CRF_TITLE AS CRF_NAME,
                    Q.QA_StartDate,
                    Q.QA_EndDate,
                    Q.QA_Assign_To,
                    EMP1.EMP_NAME AS QA_Assign_To_Name,
                    Q.QA_AssignedDate,
                    Q.QA_Assign_By,
                    EMP2.EMP_NAME AS QA_Assign_By_Name,
                    Q.QA_Description,
                    Q.QA_Remarks,
                    D.DEV_QAStart,
                    D.DEV_QACompl,
                    D.QA_COMPLTDESCR,
                    D.QA_RESULT,
                    D.QA_BUG_RESULT,
                    Q.STATUS AS QA_Status,
                    TS.TEST_CASE,
                    TS.EXPECTED_RESULT
                FROM
                    maaf_int_crf_qadevelopers D
                    INNER JOIN MAAF_INT_CRF_QADETAILS Q 
                        ON Q.Module_Id = D.Module_Id
                    LEFT JOIN MAAF_INT_CRF_MASTERTBL M 
                        ON D.Module_Id = M.Module_Id
                    LEFT JOIN MAAF_INT_CRF_CREATION C 
                        ON D.CRF_Id = C.CRF_Id
                    LEFT JOIN EMPLOYEE_MASTER EMP1 
                        ON Q.QA_Assign_To = EMP1.EMP_CODE
                    LEFT JOIN EMPLOYEE_MASTER EMP2 
                        ON Q.QA_Assign_By = EMP2.EMP_CODE
                    LEFT JOIN MAAF_INT_CRF_TESTSUMMARY TS 
                        ON D.CRF_Id = TS.CRF_ID
                WHERE
                    Q.STATUS = 3 
                    AND D.STATUS = 3";

                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                CompletedQAList.Add(new QADetailDto
                                {
                                    // ✅ NEW FIELDS
                                    Module_Id = reader["Module_Id"] == DBNull.Value ? 0 : Convert.ToInt32(reader["Module_Id"]),
                                    CRF_ID = reader["CRF_Id"] == DBNull.Value ? 0 : Convert.ToInt32(reader["CRF_Id"]),

                                    Module_Name = reader["MODULENAME"]?.ToString(),
                                    CRF_Name = reader["CRF_NAME"]?.ToString(),
                                    // (optional: keep IDs if needed internally)
                                    // Module_Id = ...
                                    // CRF_ID = ...

                                    QA_StartDate = reader["QA_StartDate"] == DBNull.Value ? DateTime.MinValue : Convert.ToDateTime(reader["QA_StartDate"]),
                                    QA_EndDate = reader["QA_EndDate"] == DBNull.Value ? DateTime.MinValue : Convert.ToDateTime(reader["QA_EndDate"]),
                                    QA_Assign_To = Convert.ToString(reader["QA_Assign_To_Name"]),
                                    QA_Assigned_Date = reader["QA_AssignedDate"] == DBNull.Value ? DateTime.MinValue : Convert.ToDateTime(reader["QA_AssignedDate"]),
                                    QA_Assigned_By = Convert.ToString(reader["QA_Assign_By_Name"]),
                                    QA_Description = Convert.ToString(reader["QA_Description"]),
                                    QA_Remarks = Convert.ToString(reader["QA_Remarks"]),
                                    Dev_QAStart = reader["DEV_QAStart"] == DBNull.Value ? DateTime.MinValue : Convert.ToDateTime(reader["DEV_QAStart"]),
                                    Dev_QACompl = reader["DEV_QACompl"] == DBNull.Value ? DateTime.MinValue : Convert.ToDateTime(reader["DEV_QACompl"]),
                                    QA_Completion_Description = Convert.ToString(reader["QA_COMPLTDESCR"]),
                                    QA_Result = reader["QA_RESULT"]?.ToString(),
                                    QA_Bug_result = reader["QA_BUG_RESULT"]?.ToString(),
                                    QA_Status = Convert.ToString(reader["QA_Status"]),
                                    TEST_CASE = reader["TEST_CASE"]?.ToString(),
                                    EXPECTED_RESULT = reader["EXPECTED_RESULT"]?.ToString()
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                return Content("Error: " + ex.Message);
            }

            ViewBag.DeveloperList = GetDeveloperDropdown();
            return View("CompletedQAListTechlead", CompletedQAList);
        }
        //developer dropdown
        private List<SelectBrsTitle> GetDeveloperDropdown()
        {
            var developerList = new List<SelectBrsTitle>();

            try
            {
                MaafinDBHelper mdh = new MaafinDBHelper();
                mdh.Connection();
                string constr = mdh.conStr1;

                using (OracleConnection con = new OracleConnection(constr))
                {
                    con.Open();

                    string query = @"
                SELECT emp_code, emp_name
                    FROM employee_master
                    WHERE department_id = 738
                      AND status_id = 1
                      AND post_id NOT IN (975, 886, 520)
                     ";

                    using (OracleCommand cmd = new OracleCommand(query, con))
                    using (OracleDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            developerList.Add(new SelectBrsTitle
                            {
                                Value = reader["emp_code"].ToString(),
                                Text = reader["emp_name"].ToString()
                            });
                        }
                    }
                }
            }
            catch
            {
                // Optional: Handle error logging
            }

            return developerList;
        }
        public ActionResult View_TestSummDev(int moduleId, int crfId)
        {
            // ✅ Session check
            if (Session["user_id"] == null)
            {
                return Content("Session expired. Please login again.");
            }

            ViewTestSummaryModel model = new ViewTestSummaryModel();

            try
            {
                MaafinDBHelper mdh = new MaafinDBHelper();
                mdh.Connection();
                string constr = mdh.conStr1;

                using (OracleConnection con = new OracleConnection(constr))
                {
                    con.Open();

                    #region 1. Main Test Summary + QA + DEV

                    using (var cmd = con.CreateCommand())
                    {
                        cmd.BindByName = true;
                        cmd.CommandText = @"
SELECT
    TI.INFORMATION_ID,
    TI.MODULE_ID,
    M.MODULENAME,
    TI.CRF_ID,
    C.ASS_CRF_TITLE,
    TI.TEST_SCOPE,
    TI.TEST_ENVIRONMENT,
    TI.QA_ActualResult,
    TI.TOTAL,
    TI.PASS,
    TI.FAIL,
    TI.NOT_EXECUTED,
    TI.ITERATION,

    QA.QA_STARTDATE,
    QA.QA_ENDDATE,
    EMP1.EMP_NAME AS QA_Assign_To_Name,
    QA.QA_ASSIGNEDDATE,
    EMP2.EMP_NAME AS QA_Assign_By_Name,
    QA.QA_DESCRIPTION,
    QA.QA_REMARKS,
    DEV.DEV_QASTART,
    DEV.DEV_QACOMPL,
    DEV.QA_COMPLTDESCR,
    DEV.QA_RESULT,
    DEV.QA_BUG_RESULT,
    QA.STATUS AS QA_STATUS

FROM MAAF_INT_CRF_TESTINFORMATION TI
LEFT JOIN MAAF_INT_CRF_QADETAILS QA ON QA.MODULE_ID = TI.MODULE_ID AND QA.CRF_ID = TI.CRF_ID
LEFT JOIN EMPLOYEE_MASTER EMP1 ON QA.QA_ASSIGN_TO = EMP1.EMP_CODE
LEFT JOIN EMPLOYEE_MASTER EMP2 ON QA.QA_ASSIGN_BY = EMP2.EMP_CODE
LEFT JOIN MAAF_INT_CRF_QADEVELOPERS DEV ON DEV.MODULE_ID = TI.MODULE_ID AND DEV.CRF_ID = TI.CRF_ID
LEFT JOIN MAAF_INT_CRF_MASTERTBL M ON M.MODULE_ID = TI.MODULE_ID
LEFT JOIN MAAF_INT_CRF_CREATION C ON C.CRF_ID = TI.CRF_ID
WHERE TI.MODULE_ID = :moduleId AND TI.CRF_ID = :crfId";

                        cmd.Parameters.Add(new OracleParameter("moduleId", moduleId));
                        cmd.Parameters.Add(new OracleParameter("crfId", crfId));

                        using (var reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                model.InformationId = reader["INFORMATION_ID"] == DBNull.Value ? 0 : Convert.ToInt32(reader["INFORMATION_ID"]);
                                model.ModuleId = reader["MODULE_ID"] == DBNull.Value ? 0 : Convert.ToInt32(reader["MODULE_ID"]);
                                model.ModuleName = reader["MODULENAME"]?.ToString();
                                model.CrfId = reader["CRF_ID"] == DBNull.Value ? 0 : Convert.ToInt32(reader["CRF_ID"]);
                                model.CrfTitle = reader["ASS_CRF_TITLE"]?.ToString();

                                model.TestScope = reader["TEST_SCOPE"]?.ToString();
                                model.TestEnvironment = reader["TEST_ENVIRONMENT"]?.ToString();
                                model.ActualResult = reader["QA_ActualResult"]?.ToString();

                                model.Total = reader["TOTAL"] == DBNull.Value ? 0 : Convert.ToInt32(reader["TOTAL"]);
                                model.Pass = reader["PASS"] == DBNull.Value ? 0 : Convert.ToInt32(reader["PASS"]);
                                model.Fail = reader["FAIL"] == DBNull.Value ? 0 : Convert.ToInt32(reader["FAIL"]);
                                model.NotExecuted = reader["NOT_EXECUTED"] == DBNull.Value ? 0 : Convert.ToInt32(reader["NOT_EXECUTED"]);
                                model.Iteration = reader["ITERATION"] == DBNull.Value ? 0 : Convert.ToInt32(reader["ITERATION"]);

                                model.QA_StartDate = reader["QA_STARTDATE"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["QA_STARTDATE"]);
                                model.QA_EndDate = reader["QA_ENDDATE"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["QA_ENDDATE"]);
                                model.QA_Assign_To_Name = reader["QA_Assign_To_Name"]?.ToString();
                                model.QA_AssignedDate = reader["QA_ASSIGNEDDATE"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["QA_ASSIGNEDDATE"]);
                                model.QA_Assign_By_Name = reader["QA_Assign_By_Name"]?.ToString();
                                model.QA_Description = reader["QA_DESCRIPTION"]?.ToString();
                                model.QA_Remarks = reader["QA_REMARKS"]?.ToString();
                                model.QA_Status = reader["QA_STATUS"]?.ToString();

                                model.Dev_QAStart = reader["DEV_QASTART"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["DEV_QASTART"]);
                                model.Dev_QACompl = reader["DEV_QACOMPL"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["DEV_QACOMPL"]);
                                model.QA_CompletedDescription = reader["QA_COMPLTDESCR"]?.ToString();
                                model.QA_Result = reader["QA_RESULT"]?.ToString();
                                model.QA_Bug_Result = reader["QA_BUG_RESULT"]?.ToString();
                            }
                        }
                    }

                    #endregion

                    #region 2. Prerequisites

                    model.Prerequisites = new List<PrerequisiteModel>();

                    using (var cmdPre = con.CreateCommand())
                    {
                        cmdPre.BindByName = true;
                        cmdPre.CommandText = @"
SELECT t.PREREQUISITE_ID, t.STATUS, p.PREREQUISITES
FROM MAAF_INT_CRF_PREREQUISITE_TEST t
JOIN MAAF_INT_CRF_PREREQUISITE_MST p ON t.PREREQUISITE_ID = p.PREREQUISITE_ID
WHERE t.MODULE_ID = :moduleId AND t.CRF_ID = :crfId";

                        cmdPre.Parameters.Add(new OracleParameter("moduleId", moduleId));
                        cmdPre.Parameters.Add(new OracleParameter("crfId", crfId));

                        using (var reader = cmdPre.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                model.Prerequisites.Add(new PrerequisiteModel
                                {
                                    PrerequisiteId = reader["PREREQUISITE_ID"] == DBNull.Value ? 0 : Convert.ToInt32(reader["PREREQUISITE_ID"]),
                                    Status = reader["STATUS"] == DBNull.Value ? 0 : Convert.ToInt32(reader["STATUS"]),
                                    PrerequisiteText = reader["PREREQUISITES"]?.ToString()
                                });
                            }
                        }
                    }

                    #endregion

                    #region 3. Checklist Coverage

                    model.ChecklistCoverages = new List<ChecklistCoverageModel>();

                    using (var cmdCheck = con.CreateCommand())
                    {
                        cmdCheck.BindByName = true;
                        cmdCheck.CommandText = @"
SELECT t.CHECKLIST_ID, t.STATUS, m.CHECKLIST_AREA, m.POINTS
FROM MAAF_INT_CRF_CHECKCOV_TEST t
JOIN MAAF_INT_CRF_CHECKCOV m ON t.CHECKLIST_ID = m.CHECKLIST_ID
WHERE t.MODULE_ID = :moduleId AND t.CRF_ID = :crfId";

                        cmdCheck.Parameters.Add(new OracleParameter("moduleId", moduleId));
                        cmdCheck.Parameters.Add(new OracleParameter("crfId", crfId));

                        using (var reader = cmdCheck.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                model.ChecklistCoverages.Add(new ChecklistCoverageModel
                                {
                                    ChecklistId = reader["CHECKLIST_ID"] == DBNull.Value ? 0 : Convert.ToInt32(reader["CHECKLIST_ID"]),
                                    Status = reader["STATUS"]?.ToString(),
                                    ChecklistArea = reader["CHECKLIST_AREA"]?.ToString(),
                                    ChecklistPoints = reader["POINTS"]?.ToString()
                                });
                            }
                        }
                    }

                    #endregion

                    #region 4. Test Cases

                    model.TestCases = new List<TestCaseModel>();

                    using (var cmdTest = con.CreateCommand())
                    {
                        cmdTest.BindByName = true;
                        cmdTest.CommandText = @"
SELECT TEST_CASE, EXPECTED_RESULT, ACTUAL_RESULT, TESTCASE_RESULT
FROM MAAF_INT_CRF_TESTSUMMARY
WHERE MODULE_ID = :moduleId AND CRF_ID = :crfId";

                        cmdTest.Parameters.Add(new OracleParameter("moduleId", moduleId));
                        cmdTest.Parameters.Add(new OracleParameter("crfId", crfId));

                        using (var reader = cmdTest.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                model.TestCases.Add(new TestCaseModel
                                {
                                    TestCase = reader["TEST_CASE"]?.ToString(),
                                    ExpectedResult = reader["EXPECTED_RESULT"]?.ToString(),
                                    ActualResult = reader["ACTUAL_RESULT"]?.ToString(),
                                    TestCaseResult = reader["TESTCASE_RESULT"]?.ToString()
                                });
                            }
                        }
                    }

                    #endregion
                }
            }
            catch (Exception ex)
            {
                return Content("ERROR: " + ex.ToString());
            }

            // ✅ IMPORTANT: Put this file in Views/Shared/
            return PartialView("~/Views/Techlead/Dev_Test_Summary.cshtml", model);
        }





        [HttpPost]
        public JsonResult Mark_QAVerified(FormCollection form)
        {
            try
            {
                int moduleId = Convert.ToInt32(form["moduleId"]);
                string remarks = form["remarks"];

                // Collect CRF_IDs from the form (example: "qaDetails[0].CRF_ID")
                var qaDetails = new List<QADetailDto>();
                foreach (var key in form.AllKeys)
                {
                    if (key.StartsWith("qaDetails[") && key.EndsWith("].CRF_ID"))
                    {
                        int crfId = Convert.ToInt32(form[key]);
                        qaDetails.Add(new QADetailDto { CRF_ID = crfId });
                    }
                }

                MaafinDBHelper mdh = new MaafinDBHelper();
                mdh.Connection();
                string constr = mdh.conStr1;

                using (OracleConnection con = new OracleConnection(constr))
                {
                    con.Open();
                    int currentUser = Convert.ToInt32(HttpContext.Session["user_id"]);

                    // Step 1: Check pending CRFs
                    var notCompletedCRFs = con.Query<int>(
                        @"SELECT CRF_ID 
                  FROM MAAF_INT_CRF_QADETAILS 
                  WHERE MODULE_ID = :ModuleId 
                    AND (STATUS IS NULL OR STATUS != 3)",
                        new { ModuleId = moduleId }).ToList();

                    if (notCompletedCRFs.Any())
                    {
                        return Json(new
                        {
                            success = false,
                            message = "There are pending CRFs for QA in this module.",
                            pendingIds = notCompletedCRFs
                        });
                    }

                    // Step 2: Process QA verification
                    using (var transaction = con.BeginTransaction())
                    {
                        foreach (var item in qaDetails)
                        {
                            // Get QA_RESULT from developers table
                            string qaResult = con.ExecuteScalar<string>(
                                @"SELECT QA_RESULT 
                          FROM maaf_int_crf_qadevelopers 
                          WHERE MODULE_ID = :ModuleId AND CRF_ID = :CrfId",
                                new { ModuleId = moduleId, CrfId = item.CRF_ID });

                            if (string.Equals(qaResult?.Trim(), "PASS", StringComparison.OrdinalIgnoreCase))
                            {
                                // Update QADETAILS
                                con.Execute(
                                    @"UPDATE MAAF_INT_CRF_QADETAILS 
                              SET STATUS = 4,
                                  QA_VERIFIED_DT = SYSDATE,
                                  QA_VERF_REMARKS = :Remarks
                              WHERE MODULE_ID = :ModuleId 
                                AND CRF_ID = :CrfId",
                                    new
                                    {
                                        ModuleId = moduleId,
                                        CrfId = item.CRF_ID,
                                        Remarks = string.IsNullOrWhiteSpace(remarks) ? "Verified by QA" : remarks
                                    }, transaction);

                                // Update developer QA table
                                con.Execute(
                                    @"UPDATE maaf_int_crf_qadevelopers 
                              SET STATUS = 4
                              WHERE MODULE_ID = :ModuleId AND CRF_ID = :CrfId",
                                    new { ModuleId = moduleId, CrfId = item.CRF_ID }, transaction);
                            }
                            else
                            {
                                Console.WriteLine($"CRF_ID {item.CRF_ID} skipped (QA_RESULT = {qaResult})");
                            }
                        }

                        // Step 3: Update master table ONCE
                        con.Execute(
                            @"UPDATE MAAF_INT_CRF_MASTERTBL 
                      SET STATUS = 25 
                      WHERE MODULE_ID = :ModuleId",
                            new { ModuleId = moduleId }, transaction);

                        transaction.Commit();
                    }

                    return Json(new
                    {
                        success = true,
                        message = "QA Verified for all completed CRF Modules"
                    });
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Error occurred: " + ex.Message });
            }
        }



        [HttpGet]
        public ActionResult QAVerifiedModules()
        {
            List<QADetailDto> verifiedQAList = new List<QADetailDto>();

            try
            {
                string currentUserId = Convert.ToString(Session["user_id"]);
                MaafinDBHelper mdh = new MaafinDBHelper();
                mdh.Connection();
                string constr = mdh.conStr1;

                using (OracleConnection con = new OracleConnection(constr))
                {
                    con.Open();

                    using (var cmd = con.CreateCommand())
                    {
                        cmd.BindByName = true;
                        cmd.CommandText = @"
                            SELECT
                            M.Module_Id,
                            M.ModuleType,
                            M.ModuleName,
                            M.Module_Title,
                            M.SubmittedBy,
                            M.SubmittedDate,
                            Q.QA_StartDate,
                            Q.QA_EndDate,
                            Q.QA_AssignedDate,               -- Add this
                            Q.QA_Assign_By,                 -- Add this
                            Q.QA_Description,               -- Add this
                            Q.QA_Remarks,                   -- Add this
                            Q.STATUS AS QA_Status,          -- Add this
                            D.DEV_QAStart,
                            D.DEV_QACompl,
                            D.QA_COMPLTDESCR,               -- Add this
                            D.QA_RESULT,
                            D.QA_BUG_RESULT,                -- Add this
                            EMP1.EMP_NAME AS QA_Assign_To_Name,
                            EMP2.EMP_NAME AS QA_Assign_By_Name,  -- Add join and select EMP2 for QA_Assign_By_Name
                            TS.TEST_CASE,                        -- Join and select test summary fields
                            TS.EXPECTED_RESULT,
                            Q.CRF_ID
                        FROM
                            maaf_int_crf_qadevelopers D
                            INNER JOIN MAAF_INT_CRF_QADETAILS Q ON Q.Module_Id = D.Module_Id AND Q.CRF_ID = D.CRF_ID
                            INNER JOIN MAAF_INT_CRF_MASTERTBL M ON M.MODULE_ID = D.MODULE_ID
                            LEFT JOIN EMPLOYEE_MASTER EMP1 ON Q.QA_Assign_To = EMP1.EMP_CODE
                            LEFT JOIN EMPLOYEE_MASTER EMP2 ON Q.QA_Assign_By = EMP2.EMP_CODE
                            LEFT JOIN MAAF_INT_CRF_TESTSUMMARY TS ON D.CRF_Id = TS.CRF_ID
                        WHERE
                            Q.STATUS = 4
                            AND D.STATUS = 4
                            AND M.STATUS = 21
                        ORDER BY
                            M.Module_Id";  // ✅ Filter only QA Verified modules

                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                verifiedQAList.Add(new QADetailDto
                                {
                                    Module_Id = reader["Module_Id"] == DBNull.Value ? 0 : Convert.ToInt32(reader["Module_Id"]),
                                    CRF_ID = reader["CRF_Id"] == DBNull.Value ? 0 : Convert.ToInt32(reader["CRF_Id"]),
                                    QA_StartDate = reader["QA_StartDate"] == DBNull.Value ? DateTime.MinValue : Convert.ToDateTime(reader["QA_StartDate"]),
                                    QA_EndDate = reader["QA_EndDate"] == DBNull.Value ? DateTime.MinValue : Convert.ToDateTime(reader["QA_EndDate"]),
                                    QA_Assign_To = Convert.ToString(reader["QA_Assign_To_Name"]),
                                    QA_Assigned_Date = reader["QA_AssignedDate"] == DBNull.Value ? DateTime.MinValue : Convert.ToDateTime(reader["QA_AssignedDate"]),
                                    QA_Assigned_By = Convert.ToString(reader["QA_Assign_By_Name"]),
                                    QA_Description = Convert.ToString(reader["QA_Description"]),
                                    QA_Remarks = Convert.ToString(reader["QA_Remarks"]),
                                    Dev_QAStart = reader["DEV_QAStart"] == DBNull.Value ? DateTime.MinValue : Convert.ToDateTime(reader["DEV_QAStart"]),
                                    Dev_QACompl = reader["DEV_QACompl"] == DBNull.Value ? DateTime.MinValue : Convert.ToDateTime(reader["DEV_QACompl"]),
                                    QA_Completion_Description = Convert.ToString(reader["QA_COMPLTDESCR"]),
                                    QA_Result = reader["QA_RESULT"]?.ToString(),
                                    QA_Bug_result = reader["QA_BUG_RESULT"]?.ToString(),
                                    QA_Status = Convert.ToString(reader["QA_Status"]),
                                    TEST_CASE = reader["TEST_CASE"]?.ToString(),
                                    EXPECTED_RESULT = reader["EXPECTED_RESULT"]?.ToString()
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                return Content("Error: " + ex.Message);
            }

            return View("QAVerifiedModules", verifiedQAList); // Create a view named QAVerifiedModules.cshtml
        }




       

        [HttpGet]
        public ActionResult FailedQADetailsModal(int moduleId, int crfId)
        {
            QADetailDto qaDetail = null;

            try
            {
                MaafinDBHelper mdh = new MaafinDBHelper();
                mdh.Connection();
                string constr = mdh.conStr1;

                using (OracleConnection con = new OracleConnection(constr))
                {
                    con.Open();
                    using (var cmd = con.CreateCommand())
                    {
                        cmd.BindByName = true;
                        cmd.CommandText = @"
                SELECT
                    D.Module_Id,
                    D.CRF_Id,
                    Q.QA_StartDate,
                    Q.QA_EndDate,
                    Q.QA_Assign_To,
                    EMP1.EMP_NAME AS QA_Assign_To_Name,
                    Q.QA_AssignedDate,
                    Q.QA_Assign_By,
                    EMP2.EMP_NAME AS QA_Assign_By_Name,
                    Q.QA_Description,
                    Q.QA_Remarks,
                    D.DEV_QAStart,
                    D.DEV_QACompl,
                    D.QA_COMPLTDESCR,
                    D.QA_RESULT,
                    D.QA_BUG_RESULT,
                    Q.STATUS AS QA_Status,
                    TS.TEST_CASE,
                    TS.EXPECTED_RESULT
                FROM
                    maaf_int_crf_qadevelopers D
                    INNER JOIN MAAF_INT_CRF_QADETAILS Q ON Q.Module_Id = D.Module_Id AND Q.CRF_ID = D.CRF_ID
                    LEFT JOIN EMPLOYEE_MASTER EMP1 ON Q.QA_Assign_To = EMP1.EMP_CODE
                    LEFT JOIN EMPLOYEE_MASTER EMP2 ON Q.QA_Assign_By = EMP2.EMP_CODE
                    LEFT JOIN MAAF_INT_CRF_TESTSUMMARY TS ON D.CRF_Id = TS.CRF_ID
                WHERE
                    Q.STATUS = 3 AND D.STATUS = 3
                    AND D.Module_Id = :moduleId AND D.CRF_Id = :crfId";

                        cmd.Parameters.Add(new OracleParameter("moduleId", moduleId));
                        cmd.Parameters.Add(new OracleParameter("crfId", crfId));

                        using (var reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                qaDetail = new QADetailDto
                                {
                                    Module_Id = Convert.ToInt32(reader["Module_Id"]),
                                    CRF_ID = Convert.ToInt32(reader["CRF_Id"]),
                                    QA_StartDate = reader["QA_StartDate"] == DBNull.Value ? DateTime.MinValue : Convert.ToDateTime(reader["QA_StartDate"]),
                                    QA_EndDate = reader["QA_EndDate"] == DBNull.Value ? DateTime.MinValue : Convert.ToDateTime(reader["QA_EndDate"]),
                                    QA_Assign_To = Convert.ToString(reader["QA_Assign_To_Name"]),
                                    QA_Assigned_Date = reader["QA_AssignedDate"] == DBNull.Value ? DateTime.MinValue : Convert.ToDateTime(reader["QA_AssignedDate"]),
                                    QA_Assigned_By = Convert.ToString(reader["QA_Assign_By_Name"]),
                                    QA_Description = Convert.ToString(reader["QA_Description"]),
                                    QA_Remarks = Convert.ToString(reader["QA_Remarks"]),
                                    Dev_QAStart = reader["DEV_QAStart"] == DBNull.Value ? DateTime.MinValue : Convert.ToDateTime(reader["DEV_QAStart"]),
                                    Dev_QACompl = reader["DEV_QACompl"] == DBNull.Value ? DateTime.MinValue : Convert.ToDateTime(reader["DEV_QACompl"]),
                                    QA_Completion_Description = Convert.ToString(reader["QA_COMPLTDESCR"]),
                                    QA_Result = reader["QA_RESULT"]?.ToString(),
                                    QA_Bug_result = reader["QA_BUG_RESULT"]?.ToString(),
                                    QA_Status = reader["QA_Status"]?.ToString(),
                                    TEST_CASE = reader["TEST_CASE"]?.ToString(),
                                    EXPECTED_RESULT = reader["EXPECTED_RESULT"]?.ToString()
                                };
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                return Content("Error: " + ex.Message);
            }

            if (qaDetail == null)
                return Content("No QA data found for the selected CRF.");

            // Build view model
            var model = new FailedQAModalViewModel
            {
                Module_Id = qaDetail.Module_Id,
                CRF_ID = qaDetail.CRF_ID,
                QA_Result = qaDetail.QA_Result,
                QA_Bug_result = qaDetail.QA_Bug_result,
                QA_Assign_To = qaDetail.QA_Assign_To,
                QA_Assigned_By = qaDetail.QA_Assigned_By,
                QA_Assigned_Date = qaDetail.QA_Assigned_Date,
                QA_StartDate = qaDetail.QA_StartDate,
                QA_EndDate = qaDetail.QA_EndDate,
                Dev_QAStart = qaDetail.Dev_QAStart,
                Dev_QACompl = qaDetail.Dev_QACompl,
                QA_Completion_Description = qaDetail.QA_Completion_Description,
                QA_Remarks = qaDetail.QA_Remarks,
                QA_Status = qaDetail.QA_Status,
                TEST_CASE = qaDetail.TEST_CASE,
                EXPECTED_RESULT = qaDetail.EXPECTED_RESULT,
                QA_Description = qaDetail.QA_Description,
                DeveloperList = GetDeveloperDropdown() // ← You must define this method!
            };

            return PartialView("FailedQAReassign_PartialPage", model);
        }


        public ActionResult DailyWorkForm_Techlead()
        {
            return View();
        }


        [HttpPost]
        public ActionResult Tech_DailyWorkSumbit(TechDailyWorkForm model)
        {
            try
            {
                if (Session["user_id"] == null)
                {
                    TempData["Error"] = "Session expired. Please log in again.";
                    return RedirectToAction("Login", "Login");
                }

                int TechId = Convert.ToInt32(Session["user_id"]);

                MaafinDBHelper mdh = new MaafinDBHelper();
                mdh.Connection();
                string constr = mdh.conStr1;

                using (OracleConnection con = new OracleConnection(constr))
                {
                    con.Open();

                    foreach (var task in model.Tasks)
                    {
                        using (var cmd = con.CreateCommand())
                        {
                            cmd.CommandText = @"
                        INSERT INTO MAAF_INT_CRF_DEVDAILYWORK
                          (Daily_Id, workdate, work_name, status, starttime, endtime, work_description, emp_id)
                        VALUES
                          (seq_DailyID.NEXTVAL,
                           :WorkDate,
                           :WorkName,
                           :Status,
                           TO_DATE(:StartTime, 'HH24:MI'),
                           TO_DATE(:EndTime, 'HH24:MI'),
                           :Description,
                           :EmpId)";

                            cmd.Parameters.Add("WorkDate", OracleDbType.Date).Value = model.WorkDate;
                            cmd.Parameters.Add("WorkName", OracleDbType.Varchar2).Value = task.WorkName;
                            cmd.Parameters.Add("Status", OracleDbType.Varchar2).Value = task.Status;

                            cmd.Parameters.Add("startTime", OracleDbType.Varchar2).Value = string.IsNullOrEmpty(task.StartTime) ? null : task.StartTime;
                            cmd.Parameters.Add("endTime", OracleDbType.Varchar2).Value = string.IsNullOrEmpty(task.EndTime) ? null : task.EndTime;
                            cmd.Parameters.Add("Description", OracleDbType.Varchar2).Value = task.WorkDescription;
                            cmd.Parameters.Add("EmpId", OracleDbType.Int32).Value = TechId;

                            cmd.ExecuteNonQuery();
                        }
                    }
                }

                TempData["Success"] = "Daily work saved successfully.";
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Error: " + ex.Message;
            }

            return RedirectToAction("DailyWorkForm_Techlead");
        }

        [HttpGet]
        public ActionResult GetDailyWorkList()
        {
            try
            {
                if (Session["user_id"] == null)
                {
                    return Content("error");
                }

                int developerId = Convert.ToInt32(Session["user_id"]);

                MaafinDBHelper mdh = new MaafinDBHelper();
                mdh.Connection();
                string constr = mdh.conStr1;

                using (var con = new OracleConnection(constr))
                {
                    con.Open();

                    string sql = @"
                SELECT Daily_Id, workdate, work_name, status, starttime, endtime, work_description
                FROM MAAF_INT_CRF_DEVDAILYWORK
                WHERE emp_id = :empId
                ORDER BY workdate ASC";

                    using (var cmd = new OracleCommand(sql, con))
                    {
                        cmd.Parameters.Add(new OracleParameter("empId", developerId));

                        using (var reader = cmd.ExecuteReader())
                        {
                            var list = new List<TechDailyWorkItem>();

                            while (reader.Read())
                            {
                                list.Add(new TechDailyWorkItem
                                {
                                    WorkId = !reader.IsDBNull(0) ? reader.GetInt32(0) : 0,
                                    WorkDate = !reader.IsDBNull(1) ? reader.GetDateTime(1) : DateTime.MinValue,
                                    WorkName = !reader.IsDBNull(2) ? reader.GetString(2) : string.Empty,
                                    Status = !reader.IsDBNull(3) ? reader.GetString(3) : string.Empty,
                                    StartTime = !reader.IsDBNull(4) ? reader.GetDateTime(4).ToString("HH:mm") : string.Empty,
                                    EndTime = !reader.IsDBNull(5) ? reader.GetDateTime(5).ToString("HH:mm") : string.Empty,
                                    WorkDescription = !reader.IsDBNull(6) ? reader.GetString(6) : string.Empty
                                });
                            }

                            var grouped = list
                                .GroupBy(x => x.WorkDate.Date)
                                .OrderByDescending(g => g.Key)
                                .ToList();

                            return PartialView("TechDailyWorkList_Partial", grouped);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                return Content($"<p>Error retrieving data: {ex.Message}</p>");
            }
        }

        [HttpGet]
        public ActionResult RequestedEmp_WorkDates()
        {
            if (Session["user_id"] == null)
            {
                TempData["Error"] = "Session expired. Please log in again.";
                return RedirectToAction("Login", "Login");
            }

            int developerId = Convert.ToInt32(Session["user_id"]);

            List<DevDailyWorkRequest> workDates = new List<DevDailyWorkRequest>();

            MaafinDBHelper mdh = new MaafinDBHelper();
            mdh.Connection();
            string constr = mdh.conStr1;

            using (OracleConnection con = new OracleConnection(constr))
            {
                con.Open();

                using (var cmd = con.CreateCommand())
                {
                    cmd.CommandText = @"
                                    SELECT 
                                    d.Daily_Id, 
                                    d.dt_of_req, 
                                    d.reason_for_req, 
                                    d.emp_id,
                                    e.emp_name
                                FROM 
                                    MAAF_INT_CRF_DEVDAILYWORK d
                                JOIN 
                                    EMPLOYEE_MASTER e ON d.emp_id = e.emp_code
                                WHERE 
                                    d.status_approv = 1
                                ORDER BY 
                                    d.dt_of_req DESC";

                    using (var reader = cmd.ExecuteReader())
                    {
                        int dailyIdIndex = reader.GetOrdinal("Daily_Id");
                        int dtIndex = reader.GetOrdinal("dt_of_req");
                        int reasonIndex = reader.GetOrdinal("reason_for_req");
                        int empIdIndex = reader.GetOrdinal("emp_id");
                        int empNameIndex = reader.GetOrdinal("emp_name");

                        while (reader.Read())
                        {
                            workDates.Add(new DevDailyWorkRequest
                            {
                                Daily_Id = reader.IsDBNull(dailyIdIndex) ? 0 : reader.GetInt32(dailyIdIndex),
                                DtOfReq = reader.IsDBNull(dtIndex) ? (DateTime?)null : reader.GetDateTime(dtIndex),
                                ReasonForReq = reader.IsDBNull(reasonIndex) ? null : reader.GetString(reasonIndex),
                                EmpId = reader.IsDBNull(empIdIndex) ? 0 : reader.GetInt32(empIdIndex),
                                EmpName = reader.IsDBNull(empNameIndex) ? "" : reader.GetString(empNameIndex)
                            });
                        }
                    }
                }
            }

            return View(workDates);  // Pass data to view
        }

        [HttpPost]
        public ActionResult ReqDailyWork_ApprovSubmit(int dailyId, string comment, string status)
        {
            try
            {
                if (Session["user_id"] == null)
                {
                    return Content("error");
                }

                int approverId = Convert.ToInt32(Session["user_id"]);

                // Determine status value
                int statusValue = status.ToLower() == "approve" ? 2 :
                                  status.ToLower() == "reject" ? 3 : 0;

                if (statusValue == 0)
                    return Content("error"); // Invalid status string

                MaafinDBHelper mdh = new MaafinDBHelper();
                mdh.Connection();
                string constr = mdh.conStr1;

                using (OracleConnection con = new OracleConnection(constr))
                {
                    con.Open();
                    using (var trans = con.BeginTransaction())
                    {
                        try
                        {
                            using (var updateCmd = con.CreateCommand())
                            {
                                updateCmd.Transaction = trans;

                                updateCmd.CommandText = @"
                            UPDATE MAAF_INT_CRF_DEVDAILYWORK
                            SET Approv_reason = :approv_reason,
                                approv_id = :approv_id,
                                status_approv = :status_approv
                            WHERE Daily_Id = :daily_id";

                                updateCmd.Parameters.Add("approv_reason", OracleDbType.Varchar2).Value = comment ?? "";
                                updateCmd.Parameters.Add("approv_id", OracleDbType.Int32).Value = approverId;
                                updateCmd.Parameters.Add("status_approv", OracleDbType.Int32).Value = statusValue;
                                updateCmd.Parameters.Add("daily_id", OracleDbType.Int32).Value = dailyId;

                                updateCmd.ExecuteNonQuery();
                            }

                            trans.Commit();
                        }
                        catch (Exception)
                        {
                            trans.Rollback();
                            return Content("error");
                        }
                    }
                }

                return Content("success");
            }
            catch
            {
                return Content("error");
            }
        }

        [HttpGet]
        public JsonResult GetDailyRequestApproval_Lists()
        {
            if (Session["user_id"] == null)
            {
                return Json(new { success = false }, JsonRequestBehavior.AllowGet);
            }

            List<DevDailyWorkRequest> approved = new List<DevDailyWorkRequest>();
            List<DevDailyWorkRequest> rejected = new List<DevDailyWorkRequest>();

            MaafinDBHelper mdh = new MaafinDBHelper();
            mdh.Connection();
            string constr = mdh.conStr1;

            using (OracleConnection con = new OracleConnection(constr))
            {
                con.Open();
                using (var cmd = con.CreateCommand())
                {
                    cmd.CommandText = @"
                SELECT 
                    d.Daily_Id, 
                    d.emp_id, 
                    d.dt_of_req, 
                    d.reason_for_req, 
                    e.emp_name, 
                    d.status_approv
                FROM 
                    MAAF_INT_CRF_DEVDAILYWORK d
                JOIN 
                    EMPLOYEE_MASTER e ON d.emp_id = e.emp_code
                WHERE 
                    d.status_approv IN (2, 3, 50)
                ORDER BY 
                    d.dt_of_req DESC";

                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            var dtOfReq = reader.IsDBNull(2) ? (DateTime?)null : reader.GetDateTime(2);
                            int status = reader.IsDBNull(5) ? 0 : reader.GetInt32(5);

                            var record = new DevDailyWorkRequest
                            {
                                Daily_Id = reader.GetInt32(0),
                                EmpId = reader.GetInt32(1),
                                DtOfReq = dtOfReq,
                                DtOfReqStr = dtOfReq.HasValue ? dtOfReq.Value.ToString("yyyy-MM-dd") : "",
                                ReasonForReq = reader.IsDBNull(3) ? "" : reader.GetString(3),
                                EmpName = reader.IsDBNull(4) ? "" : reader.GetString(4),
                                StatusApprov = status   // 👈 store status for UI use
                            };

                            // ✅ Status handling
                            if (status == 2 || status == 50)
                            {
                                approved.Add(record);   // Approved + Approved & Updated
                            }
                            else if (status == 3)
                            {
                                rejected.Add(record);   // Rejected
                            }
                        }
                    }
                }
            }

            return Json(new { success = true, approved, rejected }, JsonRequestBehavior.AllowGet);
        }


        [HttpGet]
        public ActionResult GetReleasedModuleFor_Verification()
        {
            List<ReleasedModuleDetails> releasedModules = new List<ReleasedModuleDetails>();

            try
            {
                MaafinDBHelper mdh = new MaafinDBHelper();
                mdh.Connection();
                string constr = mdh.conStr1;

                using (OracleConnection con = new OracleConnection(constr))
                {
                    con.Open();

                    using (var cmd = con.CreateCommand())
                    {
                        cmd.CommandText = @"
                    SELECT 
                        P.PROD_ID,
                        P.UAT_ID,
                        P.MODULE_ID,
                        M.MODULE_TITLE,
                        M.MODULENAME,
                        P.PRODUCT_DESCR,
                        P.PROD_STATUS,
                        P.PROD_DT,
                        P.RELEASE_SENT_DT, 
                        U.UAT_SENT_DT,
                        U.CLIENT_UAT_DT,
                        U.UAT_STATUS,
                        M.STATUS 
                    FROM MAAF_INT_CRF_PRODDETAILS P
                    LEFT JOIN MAAF_INT_CRF_UATDETAILS U ON P.UAT_ID = U.UAT_ID
                    LEFT JOIN MAAF_INT_CRF_MASTERTBL M ON P.MODULE_ID = M.MODULE_ID
                    WHERE 
                        U.UAT_STATUS IN (4, 5, 6)
                        AND P.PROD_STATUS IN (2, 3, 4)
                        AND M.STATUS IN (30, 31, 32)
                    ORDER BY P.PROD_DT DESC";

                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                releasedModules.Add(new ReleasedModuleDetails
                                {
                                    ProdId = reader["PROD_ID"] != DBNull.Value ? Convert.ToInt32(reader["PROD_ID"]) : 0,
                                    UatId = reader["UAT_ID"] != DBNull.Value ? Convert.ToInt32(reader["UAT_ID"]) : 0,
                                    ModuleId = reader["MODULE_ID"] != DBNull.Value ? Convert.ToInt32(reader["MODULE_ID"]) : 0,
                                    ModuleTitle = reader["MODULE_TITLE"]?.ToString(),
                                    ModuleName = reader["MODULENAME"]?.ToString(),
                                    ProductDescr = reader["PRODUCT_DESCR"]?.ToString(),
                                    ProdStatus = reader["PROD_STATUS"]?.ToString(),
                                    ProdDate = reader["PROD_DT"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["PROD_DT"]),
                                    UatSentDate = reader["UAT_SENT_DT"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["UAT_SENT_DT"]),
                                    ClientUatDate = reader["CLIENT_UAT_DT"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["CLIENT_UAT_DT"]),
                                    ReleaseSentDate = reader["RELEASE_SENT_DT"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["RELEASE_SENT_DT"]),
                                    UATStatus = reader["UAT_STATUS"]?.ToString(),
                                    MasterStatus = reader["STATUS"]?.ToString()
                                });
                            }
                        }
                    }
                }

                return View(releasedModules);
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Error fetching released modules: " + ex.Message;
                return RedirectToAction("GetReleasedModuleFor_Verification", "Techlead");
            }
        }




        


        [HttpPost]
        public ActionResult MarkModuleLive(int moduleId)
        {
            try
            {
                if (Session["user_id"] == null)
                {
                    TempData["Error"] = "Session expired. Please log in again.";
                    return RedirectToAction("Login", "Login");
                }

                int userId = Convert.ToInt32(Session["user_id"]);

                MaafinDBHelper mdh = new MaafinDBHelper();
                mdh.Connection();
                string constr = mdh.conStr1;

                using (OracleConnection con = new OracleConnection(constr))
                {
                    con.Open();
                    using (var trans = con.BeginTransaction())
                    {
                        try
                        {
                            // 1️⃣ Update UAT Details (UAT_STATUS = 4)
                            using (var updateUATCmd = con.CreateCommand())
                            {
                                updateUATCmd.Transaction = trans;
                                updateUATCmd.CommandText = @"
                            UPDATE MAAF_INT_CRF_UATDETAILS
                            SET UAT_STATUS = 5
                            WHERE MODULE_ID = :MODULE_ID";

                                updateUATCmd.Parameters.Add(":MODULE_ID", OracleDbType.Int32).Value = moduleId;
                                updateUATCmd.ExecuteNonQuery();
                            }

                            // 2️⃣ Update Production Details (PROD_STATUS = 2)
                            using (var updateProdCmd = con.CreateCommand())
                            {
                                updateProdCmd.Transaction = trans;
                                updateProdCmd.CommandText = @"
                             UPDATE MAAF_INT_CRF_PRODDETAILS
                             SET PROD_STATUS = 3,
                             RELEASE_VER_DT = SYSDATE
                             WHERE MODULE_ID = :MODULE_ID";

                                updateProdCmd.Parameters.Add(":MODULE_ID", OracleDbType.Int32).Value = moduleId;
                                updateProdCmd.ExecuteNonQuery();
                            }

                            // 3️⃣ Update Master Table (STATUS = 30)
                            using (var updateMasterCmd = con.CreateCommand())
                            {
                                updateMasterCmd.Transaction = trans;
                                updateMasterCmd.CommandText = @"
                            UPDATE MAAF_INT_CRF_MASTERTBL
                            SET STATUS = 31
                            WHERE MODULE_ID = :MODULE_ID";

                                updateMasterCmd.Parameters.Add(":MODULE_ID", OracleDbType.Int32).Value = moduleId;
                                updateMasterCmd.ExecuteNonQuery();
                            }

                            trans.Commit();
                            TempData["Success"] = "Module marked as Released successfully.";
                        }
                        catch (Exception ex)
                        {
                            trans.Rollback();
                            TempData["Error"] = "Error while updating: " + ex.Message;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Unexpected error: " + ex.Message;
            }

            return RedirectToAction("GetReleasedModuleFor_Verification");
        }



        [HttpPost]
        public JsonResult ReassignQA(int CRF_ID, int Module_Id, string NewDeveloperId)
        {
            try
            {
                // 1. Session Validation
                if (Session["user_id"] == null)
                {
                    return Json(new { success = false, message = "Session expired. Please login again." });
                }

                MaafinDBHelper mdh = new MaafinDBHelper();
                mdh.Connection();
                string constr = mdh.conStr1;

                using (OracleConnection con = new OracleConnection(constr))
                {
                    con.Open();
                    using (var trans = con.BeginTransaction())
                    {
                        try
                        {
                            // 2. Update the QA details table with the new Developer
                            // We also reset the status to 0 (Pending) so the new developer sees it as a fresh task
                            string updateSql = @"
                        UPDATE MAAF_INT_CRF_QADETAILS 
                        SET QA_ASSIGN_TO = :NewDev,
                            QA_ASSIGNEDDATE = SYSDATE,
                            STATUS = 0
                        WHERE MODULE_ID = :ModId 
                          AND CRF_ID = :CrfId";

                            using (var cmd = new OracleCommand(updateSql, con))
                            {
                                cmd.Transaction = trans;
                                cmd.Parameters.Add(new OracleParameter("NewDev", NewDeveloperId));
                                cmd.Parameters.Add(new OracleParameter("ModId", Module_Id));
                                cmd.Parameters.Add(new OracleParameter("CrfId", CRF_ID));

                                int rowsAffected = cmd.ExecuteNonQuery();

                                if (rowsAffected > 0)
                                {
                                    trans.Commit();
                                    return Json(new { success = true, message = "QA successfully reassigned." });
                                }
                                else
                                {
                                    trans.Rollback();
                                    return Json(new { success = false, message = "Record not found or update failed." });
                                }
                            }
                        }
                        catch (Exception ex)
                        {
                            trans.Rollback();
                            return Json(new { success = false, message = "Database Error: " + ex.Message });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "System Error: " + ex.Message });
            }
        }

        [HttpGet]
        public ActionResult AssignedQAList()
        {
            List<QADetailDto> qaList = new List<QADetailDto>();

            try
            {
                string currentUserId = Convert.ToString(Session["user_id"]);

                MaafinDBHelper mdh = new MaafinDBHelper();
                mdh.Connection();

                using (OracleConnection con = new OracleConnection(mdh.conStr1))
                {
                    con.Open();

                    using (var cmd = con.CreateCommand())
                    {
                        cmd.BindByName = true;

                        cmd.CommandText = @"
                    SELECT
                        Q.MODULE_ID,
                        Q.CRF_ID,
                        Q.QA_ASSIGN_TO,
                        EMP1.EMP_NAME AS QA_ASSIGN_TO_NAME,
                        Q.QA_ASSIGNEDDATE,
                        Q.QA_STARTDATE,
                        Q.QA_ENDDATE,
                        Q.QA_DESCRIPTION,
                        Q.QA_REMARKS,
                        Q.STATUS,
                        M.MODULE_TITLE
                    FROM MAAF_INT_CRF_QADETAILS Q
                    LEFT JOIN EMPLOYEE_MASTER EMP1 
                        ON Q.QA_ASSIGN_TO = EMP1.EMP_CODE
                    INNER JOIN MAAF_INT_CRF_MASTERTBL M
                        ON Q.MODULE_ID = M.MODULE_ID
                    WHERE
                        Q.STATUS = 0   -- ONLY ASSIGNED
                    ORDER BY Q.QA_ASSIGNEDDATE DESC";

                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                qaList.Add(new QADetailDto
                                {
                                    Module_Id = Convert.ToInt32(reader["MODULE_ID"]),
                                    CRF_ID = Convert.ToInt32(reader["CRF_ID"]),
                                    QA_Assign_To = reader["QA_ASSIGN_TO_NAME"]?.ToString(),
                                    QA_Assigned_Date = reader["QA_ASSIGNEDDATE"] == DBNull.Value
                                        ? DateTime.MinValue
                                        : Convert.ToDateTime(reader["QA_ASSIGNEDDATE"]),
                                    QA_StartDate = reader["QA_STARTDATE"] == DBNull.Value
                                        ? DateTime.MinValue
                                        : Convert.ToDateTime(reader["QA_STARTDATE"]),
                                    QA_EndDate = reader["QA_ENDDATE"] == DBNull.Value
                                        ? DateTime.MinValue
                                        : Convert.ToDateTime(reader["QA_ENDDATE"]),
                                    QA_Description = reader["QA_DESCRIPTION"]?.ToString(),
                                    QA_Remarks = reader["QA_REMARKS"]?.ToString(),
                                    QA_Status = reader["STATUS"]?.ToString(),
                                    Module_Title = reader["MODULE_TITLE"]?.ToString()
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                return Content("Error: " + ex.Message);
            }

            return View("AssignedQAList", qaList);
        }



        public ActionResult Index()
        {
            return View();
        }

        public ActionResult MonthlyReport()
        {
            MaafinDBHelper mdh = new MaafinDBHelper();
            mdh.Connection();
            string constr = mdh.conStr1;

            List<BRSViewModel> brsList = new List<BRSViewModel>();

            using (OracleConnection con = new OracleConnection(constr))
            {
                con.Open();

                using (var cmd = con.CreateCommand())
                {
                    cmd.BindByName = true;

                    cmd.CommandText = @"
SELECT 
       c.CRF_ID AS CRF_ID,
       m.MODULENAME,
       m.MODULE_TITLE,

       CASE TRIM(m.STATUS)
         WHEN '1' THEN 'CRF Requested'
         WHEN '2' THEN 'on progress for approval'
         WHEN '3' THEN 'on progress for approval'
         WHEN '4' THEN 'on progress for approval'
         WHEN '5' THEN 'on progress for approval'
         WHEN '6' THEN 'on progress for approval'
         WHEN '8' THEN 'Rejected'
         WHEN '9' THEN 'on progress for approval'
         WHEN '10' THEN 'on progress for approval'
         WHEN '11' THEN 'Rejected'
         WHEN '12' THEN 'Rejected'
         WHEN '13' THEN 'on progress for approval'
         WHEN '14' THEN 'on progress for approval'
         WHEN '15' THEN 'Approved'
         WHEN '16' THEN 'Development to be started'
         WHEN '17' THEN 'Development in progress'
         WHEN '18' THEN 'Development in progress'
         WHEN '19' THEN 'Development In-Progress'
         WHEN '20' THEN 'Development Completed'
         WHEN '21' THEN 'Verified by Tech Lead'
         WHEN '22' THEN 'QA in progress'
         WHEN '23' THEN 'QA Completed'
         WHEN '24' THEN 'QA in progress'
         WHEN '25' THEN 'QA verified by tech lead'
         WHEN '26' THEN 'UAT Sent'
         WHEN '27' THEN 'UAT Confirmed'
         WHEN '28' THEN 'UAT Returned'
         WHEN '29' THEN 'Production Success'
         WHEN '30' THEN 'Release Sent'
         WHEN '31' THEN 'Released (Live)'
         WHEN '32' THEN 'Closed'
         ELSE 'Unknown'
       END AS STATUS_NAME,

       m.SUBMITTEDDATE AS REQUESTED_DATE,
       c.TARGET_DATE   AS TARGET_DATE,

       c.dev_start     AS DEV_START,
       c.dev_end       AS DEV_END,
       c.man_hours     AS MAN_HOURS,

       req.EMP_NAME      AS REQUESTED_BY_NAME,
       dept.DEP_NAME     AS REQUESTED_BY_DEPT,
       assigner.EMP_NAME AS ASSIGNED_BY_NAME,
       devemp.EMP_NAME   AS DEVELOPER_NAME

FROM MASSET.MAAF_INT_CRF_MASTERTBL m

LEFT JOIN MASSET.MAAF_INT_CRF_CREATION c
       ON m.MODULE_ID = c.MODULE_ID

LEFT JOIN MASSET.EMPLOYEE_MASTER req
       ON TO_NUMBER(m.SUBMITTEDBY) = req.EMP_CODE

LEFT JOIN MASSET.DEPARTMENT_MST dept
       ON req.DEPARTMENT_ID = dept.DEP_ID

LEFT JOIN MASSET.EMPLOYEE_MASTER assigner
       ON c.ENTERED_BY = assigner.EMP_CODE

LEFT JOIN MASSET.EMPLOYEE_MASTER devemp
       ON TO_NUMBER(c.DEVELOPER) = devemp.EMP_CODE

WHERE m.status NOT IN (0, 32, 8, 11, 12)

ORDER BY m.SUBMITTEDDATE DESC";

                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            brsList.Add(new BRSViewModel
                            {
                                CRF_ID = reader["CRF_ID"]?.ToString(),

                                ModuleName = reader["MODULENAME"]?.ToString(),
                                Module_Title = reader["MODULE_TITLE"]?.ToString(),
                                StatusText = reader["STATUS_NAME"]?.ToString(),

                                SubmittedDate = reader["REQUESTED_DATE"] == DBNull.Value
                                    ? DateTime.MinValue
                                    : Convert.ToDateTime(reader["REQUESTED_DATE"]),

                                ExpectedDate = reader["TARGET_DATE"] == DBNull.Value
                                    ? (DateTime?)null
                                    : Convert.ToDateTime(reader["TARGET_DATE"]),

                                DevStartDate = reader["DEV_START"] == DBNull.Value
                                    ? (DateTime?)null
                                    : Convert.ToDateTime(reader["DEV_START"]),

                                DevEndDate = reader["DEV_END"] == DBNull.Value
                                    ? (DateTime?)null
                                    : Convert.ToDateTime(reader["DEV_END"]),

                                ManHours = reader["MAN_HOURS"] == DBNull.Value
                                    ? null
                                    : reader["MAN_HOURS"].ToString(),

                                SubmittedByName = reader["REQUESTED_BY_NAME"]?.ToString(),
                                RequestedByDepartment = reader["REQUESTED_BY_DEPT"]?.ToString(),
                                AssignedByName = reader["ASSIGNED_BY_NAME"]?.ToString(),
                                DeveloperName = reader["DEVELOPER_NAME"]?.ToString()
                            });
                        }
                    }
                }
            }

            ViewBag.IsPost = true;
            return View(brsList);
        }

        [HttpGet]
        [RoleAuthorize("TechLead")]
        public ActionResult BrsCreation()
        {
            ViewBag.Message = TempData["Message"];

            List<SelectListItem> departmentTypes = new List<SelectListItem>();
            List<SelectListItem> submittedByList = new List<SelectListItem>();

            try
            {
                MaafinDBHelper mdh = new MaafinDBHelper();
                mdh.Connection();
                string constr = mdh.conStr1;

                using (OracleConnection con = new OracleConnection(constr))
                {
                    con.Open();

                    // 🔹 Load Departments
                    string deptQuery = @"
                SELECT DISTINCT d.dep_id, d.dep_name
                FROM employee_master em
                JOIN department_mst d ON em.department_id = d.dep_id
                WHERE em.branch_id = 0
                  AND em.firm_id = 4
                  AND em.status_id = 1
                ORDER BY d.dep_name ASC";

                    using (OracleCommand cmd = new OracleCommand(deptQuery, con))
                    using (OracleDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            departmentTypes.Add(new SelectListItem
                            {
                                Text = reader["dep_name"].ToString(),
                                Value = reader["dep_id"].ToString()
                            });
                        }
                    }

                    // 🔹 Load Submitted By Users (UPDATED QUERY)
                    string userQuery = @"
                                SELECT 
                    e.emp_name,
                    e.emp_code
                FROM logininternal t
                LEFT JOIN employee_master e
                    ON t.emp_code = e.emp_code
                WHERE e.firm_id = 4
                  AND e.status_id = 1
                  AND e.branch_id = 0
                  AND (e.department_id IS NULL OR e.department_id <> 738)
                ORDER BY e.emp_name";

                    using (OracleCommand cmd = new OracleCommand(userQuery, con))
                    using (OracleDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            submittedByList.Add(new SelectListItem
                            {
                                Text = reader["emp_name"]?.ToString() ?? "Unknown",
                                Value = reader["emp_code"]?.ToString() ?? ""
                            });
                        }
                    }
                }

                ViewBag.DepartmentTypes = departmentTypes;
                ViewBag.SubmittedByList = submittedByList;
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Error loading data: " + ex.Message;
                ViewBag.DepartmentTypes = new List<SelectListItem>();
                ViewBag.SubmittedByList = new List<SelectListItem>();
            }

            return View();
        }
        [HttpPost]
        [RoleAuthorize("TechLead")]
        public ActionResult Save_BRS_TechLead(SaveBRSModel model)
        {
            if (!ModelState.IsValid)
            {
                return View("BrsCreation", model);
            }

            MaafinDBHelper mdh = new MaafinDBHelper();
            mdh.Connection();
            string constr = mdh.conStr1;

            var departmentID = Session["departmentId"] != null ? Convert.ToInt32(Session["departmentId"]) : 0;
            var uploadedBy = Session["user_id"] != null ? Convert.ToInt32(Session["user_id"]) : 0;

            var submittedBy = model.SubmittedBy; 

            string fileName = null;
            byte[] fileBytes = null;
            string fileType = null;

            if (model.SupportingFile != null && model.SupportingFile.ContentLength > 0)
            {
                fileName = Path.GetFileName(model.SupportingFile.FileName);
                fileType = model.SupportingFile.ContentType;

                using (var br = new BinaryReader(model.SupportingFile.InputStream))
                {
                    fileBytes = br.ReadBytes(model.SupportingFile.ContentLength);
                }
            }

            using (OracleConnection con = new OracleConnection(constr))
            {
                con.Open();
                using (var trans = con.BeginTransaction())
                {
                    try
                    {
                        decimal newModuleId = 0;

                        using (var cmd = con.CreateCommand())
                        {
                            cmd.Transaction = trans;
                            cmd.CommandText = @"
INSERT INTO MAAF_INT_CRF_MASTERTBL (
    module_id, moduleType, ModuleName, department_id, RequirementDesc,
    Priority, ExpectedDate, SupportingFilePath, SubmittedBy, SubmittedDate, 
    Status, module_title
) VALUES (
    module_id.NEXTVAL, :moduleType, :moduleName, :departmentId, :requirement,
    :priority, :expectedDate, '', :submittedBy, :submittedDate, 33, :module_title
)
RETURNING module_id INTO :newModuleId";

                            cmd.Parameters.Add(":moduleType", model.ModuleType);
                            cmd.Parameters.Add(":moduleName", model.ModuleName);
                            cmd.Parameters.Add(":departmentId", departmentID);
                            cmd.Parameters.Add(":requirement", model.requirement);
                            cmd.Parameters.Add(":priority", model.Priority);
                            cmd.Parameters.Add(":expectedDate", model.ExpectedDate);
                            cmd.Parameters.Add(":submittedBy", submittedBy); // ✅ dropdown value
                            cmd.Parameters.Add(":submittedDate", model.SubmittedDate);
                            cmd.Parameters.Add(":module_title", model.CRFTitle);
                            cmd.Parameters.Add(":newModuleId", OracleDbType.Decimal).Direction = ParameterDirection.Output;

                            cmd.ExecuteNonQuery();
                            newModuleId = ((OracleDecimal)cmd.Parameters[":newModuleId"].Value).Value;
                        }

                        // 💾 Save file
                        if (fileBytes != null)
                        {
                            using (var cmdFile = con.CreateCommand())
                            {
                                cmdFile.Transaction = trans;
                                cmdFile.CommandText = @"
INSERT INTO Maaf_int_CRF_Module_Files (
    FileID, module_id, FilePath, file_data, UploadedDate, UploadedBy, file_type
) VALUES (
    SEQ_CRF_Module_FileID.NEXTVAL, :module_id, :fileName, :fileData, :uploadedDate, :uploadedBy, :fileType
)";

                                cmdFile.Parameters.Add(":module_id", newModuleId);
                                cmdFile.Parameters.Add(":fileName", fileName);
                                cmdFile.Parameters.Add(":fileData", OracleDbType.Blob).Value = fileBytes;
                                cmdFile.Parameters.Add(":uploadedDate", DateTime.Now);
                                cmdFile.Parameters.Add(":uploadedBy", uploadedBy); // TechLead user
                                cmdFile.Parameters.Add(":fileType", fileType);

                                cmdFile.ExecuteNonQuery();
                            }
                        }

                        trans.Commit();
                        TempData["Message"] = "BRS submitted successfully (Tech Lead).";
                        TempData["Success"] = "Success";
                        return RedirectToAction("BrsCreation");
                    }
                    catch (Exception ex)
                    {
                        trans.Rollback();
                        TempData["Error"] = "Error while saving BRS: " + ex.Message;
                        return View("BrsCreation", model);
                    }
                }
            }
        }
        [HttpGet]
        public JsonResult GetActiveModules()
        {
            List<SelectListItem> moduleList = new List<SelectListItem>();

            try
            {
                MaafinDBHelper mdh = new MaafinDBHelper();
                mdh.Connection();
                string constr = mdh.conStr1;

                using (OracleConnection con = new OracleConnection(constr))
                {
                    con.Open();

                    string query = "SELECT f.\"MODULE_NAME\" FROM MAAF_INT_CRF_MODULE_MASTER f WHERE f.\"STATUS\" = 'Active'";
                    OracleCommand cmd = new OracleCommand(query, con);

                    using (OracleDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            string moduleName = reader["module_name"].ToString();
                            moduleList.Add(new SelectListItem
                            {
                                Text = moduleName,
                                Value = moduleName
                            });
                        }
                    }

                    con.Close();
                }

                return Json(moduleList, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(new { error = ex.Message }, JsonRequestBehavior.AllowGet);
            }
        }

        [HttpPost]
        public JsonResult DeleteDailyWork(int workId)
        {
            try
            {
                if (Session["user_id"] == null)
                {
                    return Json(new { status = "error", message = "Session expired." });
                }

                MaafinDBHelper mdh = new MaafinDBHelper();
                mdh.Connection(); // sets conStr1

                using (OracleConnection con = new OracleConnection(mdh.conStr1)) 
                {
                    con.Open();

                    string query = @"DELETE FROM MAAF_INT_CRF_DEVDAILYWORK 
                             WHERE DAILY_ID = :workId";

                    using (OracleCommand cmd = new OracleCommand(query, con))
                    {
                        cmd.Parameters.Add("workId", OracleDbType.Int32).Value = workId;

                        int rows = cmd.ExecuteNonQuery();

                        if (rows > 0)
                        {
                            return Json(new { status = "success" });
                        }
                        else
                        {
                            return Json(new { status = "error", message = "Record not found" });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                return Json(new { status = "error", message = ex.Message });
            }
        }
    }
}

