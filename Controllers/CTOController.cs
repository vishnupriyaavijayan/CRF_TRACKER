using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net.Mail;
using System.Web;
using System.Web.Mvc;
using CRF_TRACKER.App_Code;
using CRF_TRACKER.Models;
using Oracle.ManagedDataAccess.Client;
using CRF_TRACKER.Attributes;

namespace CRF_TRACKER.Controllers
{
   
    [RoleAuthorize("CTO")]
    public class CTOController : Controller
    {
        // GET: CTO

        public ActionResult CTO_Dashboard()

        {
            MaafinDBHelper mdh = new MaafinDBHelper();
            mdh.Connection();
            string constr = mdh.conStr1;

            //int todoCount = 0;
            int crfCount = 0;
            int pendingCount = 0;
            int recommendedCount = 0;
            int rejectedCount = 0;
            int returnedCount = 0;

            using (OracleConnection con = new OracleConnection(constr))
            {
                con.Open();

                //using (OracleCommand cmd = new OracleCommand("SELECT COUNT(*) FROM Maaf_int_crf_ctomst", con))
                //{
                //    todoCount = Convert.ToInt32(cmd.ExecuteScalar());
                //}

                using (OracleCommand cmd = new OracleCommand("SELECT COUNT(*) FROM MAAF_INT_CRF_MASTERTBL", con))
                {
                    crfCount = Convert.ToInt32(cmd.ExecuteScalar());
                }

                //using (OracleCommand cmd = new OracleCommand("SELECT COUNT(*) FROM MAAF_INT_CRF_MASTERTBL WHERE STATUS IN (1, 2, 3, 4, 5)", con))
                //{
                //    pendingCount = Convert.ToInt32(cmd.ExecuteScalar());
                //}

                //using (OracleCommand cmd = new OracleCommand("SELECT COUNT(*) FROM MAAF_INT_CRF_MASTERTBL WHERE STATUS IN (2, 3, 4, 5, 6)", con))
                //{
                //    recommendedCount = Convert.ToInt32(cmd.ExecuteScalar());
                //}

                using (OracleCommand cmd = new OracleCommand("SELECT COUNT(*) FROM MAAF_INT_CRF_MASTERTBL WHERE STATUS IN (8, 11, 12)", con))
                {
                    rejectedCount = Convert.ToInt32(cmd.ExecuteScalar());
                }

                using (OracleCommand cmd = new OracleCommand("SELECT COUNT(*) FROM MAAF_INT_CRF_MASTERTBL WHERE STATUS IN (9, 10, 13, 14)", con))
                {
                    returnedCount = Convert.ToInt32(cmd.ExecuteScalar());
                }
            }

            //ViewBag.ToDoCount = todoCount;
            ViewBag.CRFCount = crfCount;
            ViewBag.CTO_PendingCount = pendingCount;
            ViewBag.CTO_RecommendedCount = recommendedCount;
            ViewBag.CTO_RejectedCount = rejectedCount;
            ViewBag.CTO_ReturnedCount = returnedCount;

            return View();
        }

        [HttpGet]
        public ActionResult CTO_CRF(int? status = null)
        {
            MaafinDBHelper mdh = new MaafinDBHelper();
            mdh.Connection();
            string constr = mdh.conStr1;

            List<BRSViewModel> brsList = new List<BRSViewModel>();
            string query = "";
            string viewName = "CTO_CRF"; // CTO always lands here

            using (OracleConnection con = new OracleConnection(constr))
            {
                con.Open();
                using (var cmd = con.CreateCommand())
                {
                    

                    if (status == 12) // Rejected
                    {
                        query = @"
                SELECT 
                    m.module_id, m.ModuleType, m.ModuleName, m.department_id, m.RequirementDesc,
                    m.Priority, m.ExpectedDate, m.SubmittedBy, m.SubmittedDate, m.Status, m.module_title,
                    f.FilePath, f.file_type, f.UploadedDate
                FROM MAAF_INT_CRF_MASTERTBL m
                LEFT JOIN Maaf_int_CRF_Module_Files f 
                       ON m.module_id = f.module_id
                WHERE m.Status IN (8,11,12)
                ORDER BY m.SubmittedDate DESC";

                        viewName = "RejectedView";
                    }
                    else if (status == 14) // Returned
                    {
                        query = @"
                SELECT 
                    m.module_id, m.ModuleType, m.ModuleName, m.department_id, m.RequirementDesc,
                    m.Priority, m.ExpectedDate, m.SubmittedBy, m.SubmittedDate, m.Status, m.module_title,
                    f.FilePath, f.file_type, f.UploadedDate
                FROM MAAF_INT_CRF_MASTERTBL m
                LEFT JOIN Maaf_int_CRF_Module_Files f 
                       ON m.module_id = f.module_id
                WHERE m.Status IN (9,10,13,14)
                ORDER BY m.SubmittedDate DESC";

                        viewName = "ReturnedView";
                    }
                    else
                    {
                        // ✅ CTO MAIN VIEW (NO Pending / NO Recommended)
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

                        viewName = "CTO_CRF";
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
                                    : Convert.ToDateTime(reader["UploadedDate"])
                            });
                        }
                    }
                }
            }

            return View(viewName, brsList);
        }


        [HttpGet]
        public ActionResult CRFProgress_CTO()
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
        public ActionResult GetCRFProgressPartial_CTO(int module_id)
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
                            WHERE M.module_id = :module_id";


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
                            model.CRF_Verified_Date = reader["crf_verifieddate"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["crf_verifieddate"]);
                            model.QA_Start_Date = reader["qa_startdate"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["qa_startdate"]);
                            model.QA_End_Date = reader["qa_enddate"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["qa_enddate"]);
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

            return PartialView("GetCRFProgressPartial_CTO", model);
        }

        [HttpGet]
        [RoleAuthorize("CTO")]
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
                    cmd.CommandText = @"
                SELECT file_data, file_type 
                FROM maaf_int_crf_module_files 
                WHERE module_id = :moduleId";

                    cmd.Parameters.Add(new OracleParameter("moduleId", moduleId));

                    using (var reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            byte[] fileBytes = reader["file_data"] as byte[];
                            string fileType = reader["file_type"].ToString();

                            return File(fileBytes, fileType);
                        }
                    }
                }
            }

            return HttpNotFound("File not found.");
        }


        public ActionResult TODO_View()

        {
            return View();
        }

        [HttpPost]
        public ActionResult TODO_Submit(List<TodoModel> todos)
        {
            try
            {
                if (Session["user_id"] == null)
                {
                    TempData["Error"] = "Session expired. Please log in again.";
                    return RedirectToAction("Login", "Login");
                }

                MaafinDBHelper mdh = new MaafinDBHelper();
                mdh.Connection();
                string constr = mdh.conStr1;

                using (OracleConnection con = new OracleConnection(constr))
                {
                    con.Open();

                    foreach (var model in todos)
                    {
                        // Send email if requested
                        if (model.SENT_MAIL == "true" && !string.IsNullOrWhiteSpace(model.MAIL_ID))
                        {
                            try
                            {
                                string subject = model.TODO_TITLE;
                                string body = $@"
                                    Dear {model.MAIL_ID.Split('@')[0]},<br/><br/>
                                    <strong>From Time:</strong> {model.FROM_TIME.ToString(@"hh\:mm")}<br/>
                                    <strong>To Time:</strong> {model.TO_TIME.ToString(@"hh\:mm")}<br/><br/>
                                    <strong>Description:</strong> {model.TODO_DESCR}<br/><br/>
                                    {model.MAIL_CONTENT}<br/><br/>
                                    Thank you,<br/>
                                    ASHAMS P KARUNAN<br/>
                                    Chief Technology Officer<br/>";

                                MailMessage mail = new MailMessage();
                                mail.To.Add(model.MAIL_ID);
                                mail.CC.Add("techlead@maafin.in");
                                mail.Subject = subject;
                                mail.Body = body;
                                mail.IsBodyHtml = true;

                                SmtpClient smtp = new SmtpClient();
                                smtp.Send(mail);
                            }
                            catch (Exception mailEx)
                            {
                                TempData["Error"] = $"Error sending mail to {model.MAIL_ID}: {mailEx.Message}";
                                continue; // Skip to next record
                            }
                        }

                        using (var cmd = con.CreateCommand())
                        {
                            cmd.CommandText = @"
                        INSERT INTO Maaf_int_crf_ctomst (
                            TODO_ID,
                            TODO_DATE,
                            FROM_TIME,
                            TO_TIME,
                            VENUE,
                            TODO_TITLE,
                            TODO_DESCR,
                            SENT_MAIL,
                            MAIL_ID,
                            MAIL_CONTENT
                        ) VALUES (
                            SEQ_TODO_ID.NEXTVAL,
                            :todo_date,
                            TO_DATE(:from_time, 'HH24:MI'), 
                            TO_DATE(:to_time, 'HH24:MI'), 
                            :venue,
                            :todo_title,
                            :todo_descr,
                            :sent_mail,
                            :mail_id,
                            :mail_content
                        )";

                            cmd.Parameters.Add("todo_date", OracleDbType.Date).Value = model.TODO_DATE;
                            cmd.Parameters.Add("from_time", OracleDbType.Varchar2).Value = model.FROM_TIME.ToString(@"hh\:mm");
                            cmd.Parameters.Add("to_time", OracleDbType.Varchar2).Value = model.TO_TIME.ToString(@"hh\:mm");
                            cmd.Parameters.Add("venue", OracleDbType.Varchar2).Value = model.VENUE;
                            cmd.Parameters.Add("todo_title", OracleDbType.Varchar2).Value = model.TODO_TITLE;
                            cmd.Parameters.Add("todo_descr", OracleDbType.Varchar2).Value = model.TODO_DESCR;
                            cmd.Parameters.Add("sent_mail", OracleDbType.Varchar2).Value = model.SENT_MAIL ?? "No";
                            cmd.Parameters.Add("mail_id", OracleDbType.Varchar2).Value = model.MAIL_ID ?? "";
                            cmd.Parameters.Add("mail_content", OracleDbType.Varchar2).Value = model.MAIL_CONTENT ?? "";

                            cmd.ExecuteNonQuery();
                        }
                    }
                }

                TempData["Success"] = "ToDo items added successfully.";
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Error saving ToDo items: " + ex.Message;
            }

            return RedirectToAction("TODO_View");
        }

        [HttpGet]
        public ActionResult GetTodoList()
        {
            List<TodoModel> todoList = new List<TodoModel>();

            // Load from DB:
            MaafinDBHelper mdh = new MaafinDBHelper();
            mdh.Connection();
            string constr = mdh.conStr1;

            using (OracleConnection con = new OracleConnection(constr))
            {
                con.Open();

                using (OracleCommand cmd = con.CreateCommand())
                {
                    cmd.CommandText = "SELECT TODO_DATE, FROM_TIME, TO_TIME, VENUE, TODO_TITLE, TODO_DESCR, SENT_MAIL, MAIL_ID, MAIL_CONTENT FROM MAAF_INT_CRF_CTOMST ORDER BY TODO_DATE DESC";

                    using (OracleDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            todoList.Add(new TodoModel
                            {
                                TODO_DATE = reader.IsDBNull(0) ? DateTime.MinValue : reader.GetDateTime(0),
                                FROM_TIME = reader.IsDBNull(1) ? TimeSpan.Zero : reader.GetDateTime(1).TimeOfDay,
                                TO_TIME = reader.IsDBNull(2) ? TimeSpan.Zero : reader.GetDateTime(2).TimeOfDay,
                                VENUE = reader.IsDBNull(3) ? string.Empty : reader.GetString(3),
                                TODO_TITLE = reader.IsDBNull(4) ? string.Empty : reader.GetString(4),
                                TODO_DESCR = reader.IsDBNull(5) ? string.Empty : reader.GetString(5),
                                SENT_MAIL = reader.IsDBNull(6) ? "false" : reader.GetString(6),
                                MAIL_ID = reader.IsDBNull(7) ? string.Empty : reader.GetString(7),
                                MAIL_CONTENT = reader.IsDBNull(8) ? string.Empty : reader.GetString(8)
                            });
                        }
                    }
                }
            }

            return PartialView("TODO_ListPartial", todoList);
        }

        public ActionResult DailyWorkForm_CTO()
        {
            return View();
        }


        [HttpPost]
        public ActionResult DailyWorkSubmit(DevDailyWorkUpdates model)
        {
            OracleTransaction trans = null;

            try
            {
                if (Session["user_id"] == null)
                {
                    TempData["Error"] = "Session expired. Please log in again.";
                    return RedirectToAction("Login", "Login");
                }

                int developerId = Convert.ToInt32(Session["user_id"]);

                MaafinDBHelper mdh = new MaafinDBHelper();
                mdh.Connection();
                string constr = mdh.conStr1;

                using (OracleConnection con = new OracleConnection(constr))
                {
                    con.Open();
                    trans = con.BeginTransaction();

                    if (model?.Tasks == null || !model.Tasks.Any())
                    {
                        return Content("error|No tasks submitted.");
                    }

                    foreach (var task in model.Tasks)
                    {
                        using (var insertCmd = con.CreateCommand())
                        {
                            insertCmd.Transaction = trans;

                            insertCmd.CommandText = @"
                        INSERT INTO MAAF_INT_CRF_CTODAILYWORK (
                            WORK_ID,
                            WORKNAME,
                            WORKDATE,
                            STARTTIME,
                            ENDTIME,
                            STATUS,
                            WORKDESCRIPTION
                        )
                        VALUES (
                            CTOSEQ_WORK_ID.NEXTVAL,
                            :workname,
                            SYSDATE,
                            :startTime,
                            :endTime,
                            :status,
                            :workDescription
                        )";

                            insertCmd.Parameters.Add("workname", OracleDbType.Varchar2).Value =
                                string.IsNullOrEmpty(task.WorkName) ? DBNull.Value : (object)task.WorkName;

                            insertCmd.Parameters.Add("startTime", OracleDbType.TimeStamp).Value =
                                string.IsNullOrEmpty(task.StartTime)
                                ? DBNull.Value
                                : (object)DateTime.ParseExact(task.StartTime, "HH:mm", CultureInfo.InvariantCulture);

                            insertCmd.Parameters.Add("endTime", OracleDbType.TimeStamp).Value =
                                string.IsNullOrEmpty(task.EndTime)
                                ? DBNull.Value
                                : (object)DateTime.ParseExact(task.EndTime, "HH:mm", CultureInfo.InvariantCulture);

                            insertCmd.Parameters.Add("status", OracleDbType.Varchar2).Value = task.Status ?? "";

                            insertCmd.Parameters.Add("workDescription", OracleDbType.Varchar2).Value =
                                string.IsNullOrEmpty(task.WorkDescription) ? DBNull.Value : (object)task.WorkDescription;

                            insertCmd.ExecuteNonQuery();
                        }
                    }

                    trans.Commit();
                }

                return Content("success|Daily work submitted successfully.");
            }
            catch (Exception ex)
            {
                // Rollback if transaction exists and hasn't already been committed
                if (trans != null)
                {
                    try { trans.Rollback(); } catch { /* ignore rollback errors */ }
                }

                return Content("error|Transaction failed: " + ex.Message);
            }
        }



        [HttpGet]
        public ActionResult GetDailyWork()
        {
            List<DailyTaskEntry> DailyWorkList = new List<DailyTaskEntry>();

            MaafinDBHelper mdh = new MaafinDBHelper();
            mdh.Connection();
            string constr = mdh.conStr1;

            using (OracleConnection con = new OracleConnection(constr))
            {
                con.Open();

                using (OracleCommand cmd = con.CreateCommand())
                {
                    cmd.CommandText = @"
                SELECT WORK_ID, WORKNAME, STATUS, STARTTIME, ENDTIME, WORKDESCRIPTION, WORKDATE
                FROM MAAF_INT_CRF_CTODAILYWORK ORDER BY WORK_ID ASC";

                    using (OracleDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            DailyWorkList.Add(new DailyTaskEntry
                            {
                                WorkId = reader["WORK_ID"] == DBNull.Value ? 0 : Convert.ToInt32(reader["WORK_ID"]),
                                WorkName = reader["WORKNAME"]?.ToString(),
                                Status = reader["STATUS"]?.ToString(),
                                StartTime = reader["STARTTIME"]?.ToString(),
                                EndTime = reader["ENDTIME"]?.ToString(),
                                WorkDescription = reader["WORKDESCRIPTION"]?.ToString(),
                                WorkDate = reader["WORKDATE"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["WORKDATE"])
                            });
                        }
                    }
                }
            }

            return PartialView("TODO_ListPartial", DailyWorkList);
        }


        [HttpGet]
        public ActionResult WorkStatus_CTO()
        {
            try
            {
                // --- Developer List ---
                List<SelectBrsTitle> developerList = new List<SelectBrsTitle>();

                MaafinDBHelper mdh = new MaafinDBHelper();
                mdh.Connection();
                string constr = mdh.conStr1;

                using (OracleConnection con = new OracleConnection(constr))
                {
                    con.Open();

                    // Fetch Developers from Department 738
                    string devQuery = "SELECT m.emp_code, m.emp_name, m.post_id \r\nFROM employee_master m \r\nWHERE m.department_id = 738 AND m.status_id = 1 AND m.post_id != 975\r\n";
                    using (OracleCommand devCmd = new OracleCommand(devQuery, con))
                    using (OracleDataReader devReader = devCmd.ExecuteReader())
                    {
                        while (devReader.Read())
                        {
                            developerList.Add(new SelectBrsTitle
                            {
                                Value = devReader["emp_code"].ToString(),
                                Text = devReader["emp_name"].ToString(),
                                PostId = !devReader.IsDBNull(devReader.GetOrdinal("post_id"))
                                       ? Convert.ToInt32(devReader["post_id"])
                                       : 0
                            });
                        }
                    }

                    con.Close();
                }

                ViewBag.DeveloperList = developerList;
                return View();
            }
            catch (Exception ex)
            {
                ViewBag.DeveloperList = new List<SelectBrsTitle>();
                // Log exception if needed
                return View();
            }
        }


        [HttpGet]
        public ActionResult GetDailyWorkList(int empId)
        {
            try
            {
                if (Session["user_id"] == null)
                {
                    TempData["Error"] = "Session expired. Please log in again.";
                    return RedirectToAction("Login", "Login");
                }

                MaafinDBHelper mdh = new MaafinDBHelper();
                mdh.Connection();
                string constr = mdh.conStr1;

                using (var con = new OracleConnection(constr))
                {
                    con.Open();

                    // 🔁 Get post_id of the selected user (empId)
                    int selectedUserPostId = 0;
                    string postIdQuery = "SELECT post_id FROM employee_master WHERE emp_code = :empCode AND status_id = 1";
                    using (var cmd = new OracleCommand(postIdQuery, con))
                    {
                        cmd.Parameters.Add(new OracleParameter("empCode", empId));
                        var result = cmd.ExecuteScalar();
                        if (result != DBNull.Value && result != null)
                        {
                            selectedUserPostId = Convert.ToInt32(result);
                        }
                        else
                        {
                            return Content("<p>Post ID not found for selected user.</p>");
                        }
                    }

                    // ✅ Determine post type
                    if (selectedUserPostId == 520 || selectedUserPostId == 886)
                    {
                        // Coordinator / Tech Lead query
                        string sql = @"
                    SELECT Daily_Id, workdate, work_name, status, starttime, endtime, work_description
                    FROM MAAF_INT_CRF_DEVDAILYWORK
                    WHERE emp_id = :empId
                    ORDER BY workdate ASC";

                        using (var cmd = new OracleCommand(sql, con))
                        {
                            cmd.Parameters.Add(new OracleParameter("empId", empId));
                            using (var reader = cmd.ExecuteReader())
                            {
                                var list = new List<CoordinatorDailyWorkItem>();
                                while (reader.Read())
                                {
                                    list.Add(new CoordinatorDailyWorkItem
                                    {
                                        WorkId = !reader.IsDBNull(0) ? reader.GetInt32(0) : 0,
                                        WorkDate = !reader.IsDBNull(1) ? reader.GetDateTime(1) : DateTime.MinValue,
                                        WorkName = !reader.IsDBNull(2) ? reader.GetString(2) : string.Empty,
                                        Status = !reader.IsDBNull(3) ? reader.GetString(3) : string.Empty,
                                        StartTime = !reader.IsDBNull(4) ? reader.GetDateTime(4).ToString("hh:mm tt") : string.Empty,
                                        EndTime = !reader.IsDBNull(5) ? reader.GetDateTime(5).ToString("hh:mm tt") : string.Empty,
                                        WorkDescription = !reader.IsDBNull(6) ? reader.GetString(6) : string.Empty
                                    });
                                }

                                var grouped = list
                                    .GroupBy(x => x.WorkDate.Date)
                                    .OrderByDescending(g => g.Key)
                                    .ToList();

                                return PartialView("CoordTech_Partial", grouped);
                            }
                        }
                    }
                    else
                    {
                        // Developer query
                        string sql = @"
                                SELECT 
                                d.Daily_Id, 
                                d.crf_id, 
                                d.taskid, 
                                d.workdate, 
                                d.work_name, 
                                d.starttime, 
                                d.endtime, 
                                d.delay_reason, 
                                d.taskdescription,
                                a.task_title,
                                c.ass_crf_title
                            FROM MAAF_INT_CRF_DEVDAILYWORK d
                            LEFT JOIN MAAF_INT_CRF_ASSIGN a ON d.taskid = a.task_id
                            LEFT JOIN MAAF_INT_CRF_CREATION c ON d.crf_id = c.crf_id
                            WHERE d.emp_id = :empId
                              AND (d.status_approv IS NULL OR d.status_approv = 4)
                            ORDER BY d.workdate ASC";

                        using (var cmd = new OracleCommand(sql, con))
                        {
                            cmd.Parameters.Add(new OracleParameter("empId", empId));
                            using (var reader = cmd.ExecuteReader())
                            {
                                var list = new List<DeveloperDailyWorkItem>();
                                while (reader.Read())
                                {
                                    list.Add(new DeveloperDailyWorkItem
                                    {
                                        WorkId = !reader.IsDBNull(0) ? Convert.ToInt32(reader.GetValue(0)) : 0,
                                        CrfId = !reader.IsDBNull(1) ? Convert.ToInt32(reader.GetValue(1)) : 0,
                                        TaskId = !reader.IsDBNull(2) ? Convert.ToInt32(reader.GetValue(2)) : 0,
                                        WorkDate = !reader.IsDBNull(3) ? Convert.ToDateTime(reader.GetValue(3)) : DateTime.MinValue,
                                        WorkName = !reader.IsDBNull(4) ? reader.GetString(4) : string.Empty,
                                        StartTime = !reader.IsDBNull(5) ? Convert.ToDateTime(reader.GetValue(5)).ToString("HH:mm") : string.Empty,
                                        EndTime = !reader.IsDBNull(6) ? Convert.ToDateTime(reader.GetValue(6)).ToString("HH:mm") : string.Empty,
                                        DelayTaskTitle = !reader.IsDBNull(7) ? reader.GetString(7) : string.Empty,
                                        WorkDescription = !reader.IsDBNull(8) ? reader.GetString(8) : string.Empty,
                                        TaskTitle = !reader.IsDBNull(9) ? reader.GetString(9) : string.Empty,  // <-- new property
                                        AssCrfTitle = !reader.IsDBNull(10) ? reader.GetString(10) : string.Empty // New property
                                    });
                                }

                                var grouped = list
                                    .GroupBy(x => x.WorkDate.Date)
                                    .OrderByDescending(g => g.Key)
                                    .ToList();

                                return PartialView("DeveloperDailyWork_Partial", grouped);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                return Content($"<p>Error retrieving data: {ex.Message}</p>");
            }
        }

        //[HttpGet]
        //public ActionResult Settings()
        //{
        //    ViewBag.Message = TempData["Message"]; // Pass TempData to ViewBag

        //    List<department> departmentList = new List<department>();
        //    List<SelectListItem> departmentTypes = new List<SelectListItem>();

        //    try
        //    {
        //        // Initialize database helper and open connection
        //        MaafinDBHelper mdh = new MaafinDBHelper();
        //        mdh.Connection();
        //        string constr = mdh.conStr1;

        //        using (OracleConnection con = new OracleConnection(constr))
        //        {
        //            con.Open();

        //            // SQL query to fetch departments
        //            string query = "SELECT d.dep_id, d.dep_name FROM department_mst d WHERE d.firm_id = 4 AND d.status = 1";
        //            OracleCommand cmd = new OracleCommand(query, con);

        //            using (OracleDataReader reader = cmd.ExecuteReader())
        //            {
        //                while (reader.Read())
        //                {
        //                    department dep = new department
        //                    {
        //                        dep_id = Convert.ToInt32(reader["dep_id"]),
        //                        dep_name = reader["dep_name"].ToString()
        //                    };

        //                    departmentList.Add(dep);

        //                    departmentTypes.Add(new SelectListItem
        //                    {
        //                        Text = dep.dep_name,
        //                        Value = dep.dep_id.ToString()
        //                    });
        //                }
        //            }

        //            con.Close();
        //        }

        //        // Create a ViewModel or use ViewBag if you don't have one
        //        ViewBag.DepartmentTypes = departmentTypes;
        //    }
        //    catch (Exception ex)
        //    {
        //        TempData["Message"] = "Error fetching departments: " + ex.Message;
        //        ViewBag.DepartmentTypes = new List<SelectListItem>();
        //    }

        //    return View();
        //}


        [HttpGet]
        public ActionResult Settings()
        {
            ViewBag.Message = TempData["Message"];

            List<SelectListItem> departmentTypes = new List<SelectListItem>();
            var model = new LoginSettingsViewModel();
            model.ExistingSettings = new List<LoginSetting>();

            try
            {
                MaafinDBHelper mdh = new MaafinDBHelper();
                mdh.Connection();
                string constr = mdh.conStr1;

                using (OracleConnection con = new OracleConnection(constr))
                {
                    con.Open();

                    // 1. Load departments
                    string deptQuery = "select distinct d.dep_id, d.dep_name\r\n  from employee_master em, department_mst d\r\n where em.branch_id = 0\r\n   and em.firm_id = 4\r\n   and em.status_id = 1\r\n   and em.department_id = d.dep_id\r\n ORDER BY d.dep_name ASC";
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

                    ViewBag.DepartmentTypes = departmentTypes;

                    // 2. Load existing login settings
                    string settingsQuery = @"
                                    SELECT 
                                    ls.dept_id,
                                    d1.dep_name AS DeptName,
                                    ls.sub_dept,
                                    d2.dep_name AS SubDeptName,
                                    ls.report_to,
                                    emp1.emp_name AS ReportToName,
                                    ls.added_by,
                                    emp2.emp_name AS AddedByName,
                                    ls.added_on
                                FROM maaf_int_crf_LoginSettings ls
                                LEFT JOIN department_mst d1 ON ls.dept_id = d1.dep_id
                                LEFT JOIN department_mst d2 ON ls.sub_dept = d2.dep_id
                                LEFT JOIN employee_master emp1 ON ls.report_to = emp1.emp_code
                                LEFT JOIN employee_master emp2 ON ls.added_by = emp2.emp_code
                                ORDER BY ls.added_on DESC";

                    using (OracleCommand cmd = new OracleCommand(settingsQuery, con))
                    using (OracleDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            model.ExistingSettings.Add(new LoginSetting
                            {
                                DeptId = Convert.ToInt32(reader["dept_id"]),
                                DeptName = reader["DeptName"].ToString(),        // add this property
                                SubDept = reader["SubDeptName"].ToString(),      // add this property
                                //ReportTo = reader["report_to"].ToString(),
                                //AddedBy = reader["added_by"].ToString(),
                                ReportTo = reader["ReportToName"].ToString(),    // Use employee name here
                                AddedBy = reader["AddedByName"].ToString(),
                                AddedOn = Convert.ToDateTime(reader["added_on"])
                            });
                        }
                    }

                    con.Close();
                }
            }
            catch (Exception ex)
            {
                TempData["Message"] = "Error fetching departments or settings: " + ex.Message;
                ViewBag.DepartmentTypes = new List<SelectListItem>();
            }

            return View(model);
        }




        [HttpGet]
        public JsonResult GetEmployeesByDepartment(int departmentId)
        {
            List<SelectListItem> employeeList = new List<SelectListItem>();

            try
            {
                MaafinDBHelper mdh = new MaafinDBHelper();
                mdh.Connection();
                string constr = mdh.conStr1;

                using (OracleConnection con = new OracleConnection(constr))
                {
                    con.Open();

                    string query = @"
                SELECT t.emp_code, t.emp_name
                FROM employee_master t
                WHERE t.status_id = 1 
                AND t.branch_id = 0 
                AND t.firm_id = 4 
                AND t.department_id = :deptId";

                    using (OracleCommand cmd = new OracleCommand(query, con))
                    {
                        cmd.Parameters.Add(new OracleParameter("deptId", departmentId));

                        using (OracleDataReader reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                employeeList.Add(new SelectListItem
                                {
                                    Text = reader["emp_name"].ToString(),
                                    Value = reader["emp_code"].ToString()
                                });
                            }
                        }
                    }

                    con.Close();
                }
            }
            catch (Exception ex)
            {
                // You can log error or return JSON with error info
            }

            return Json(employeeList, JsonRequestBehavior.AllowGet);
        }

        [HttpPost]
        public ActionResult AssignReportingPerson(LoginSettingsViewModel model)
        {
            try
            {
                MaafinDBHelper mdh = new MaafinDBHelper();
                mdh.Connection();
                string constr = mdh.conStr1;

                string currentUserId = Session["user_id"] != null ? Session["user_id"].ToString() : "Unknown";

                using (OracleConnection con = new OracleConnection(constr))
                {
                    con.Open();

                    string insertQuery = @"
                INSERT INTO maaf_int_crf_LoginSettings 
                    (dept_id, sub_dept, report_to, added_by, added_on)
                VALUES 
                    (:deptId, :subDeptId, :reportToId, :addedBy, SYSDATE)";

                    using (OracleCommand cmd = new OracleCommand(insertQuery, con))
                    {
                        cmd.Parameters.Add(new OracleParameter("deptId", model.DepartmentId));
                        cmd.Parameters.Add(new OracleParameter("subDeptId", model.SubDepartmentId));
                        cmd.Parameters.Add(new OracleParameter("reportToId", model.ReportToEmployeeId));
                        cmd.Parameters.Add(new OracleParameter("addedBy", currentUserId));

                        cmd.ExecuteNonQuery();
                    }

                    con.Close();
                }

                TempData["Message"] = "Reporting person assigned successfully.";
            }
            catch (Exception ex)
            {
                TempData["Message"] = "Error: " + ex.Message;
            }

            return RedirectToAction("Settings");
        }

        public ActionResult Index()
        {
            return View();
        }

        //[HttpGet]
        //public ActionResult MonthlyReport()
        //{
        //    ViewBag.IsPost = false;
        //    return View(new List<BRSViewModel>());
        //}

        //[HttpPost]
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
SELECT m.MODULENAME,
       m.MODULE_TITLE,
       c.CRF_ID,
       
       CASE TRIM(m.STATUS)
         WHEN '1' THEN
          'CRF Requested'
         WHEN '2' THEN
          'on progress for aprroval'
         WHEN '3' THEN
          'on progress for aprroval'
         WHEN '4' THEN
          'on progress for aprroval'
         WHEN '5' THEN
          'on progress for aprroval'
         WHEN '6' THEN
          'on progress for aprroval'
         WHEN '8' THEN
          'Rejected'
         WHEN '9' THEN
          'on progress for aprroval'
         WHEN '10' THEN
          'on progress for aprroval'
         WHEN '11' THEN
          'Rejected'
         WHEN '12' THEN
          'Rejected'
         WHEN '13' THEN
          'on progress for aprroval'
         WHEN '14' THEN
          'on progress for aprroval'
         WHEN '15' THEN
          'Aprroved'
         WHEN '16' THEN
          'Development to be started'
         WHEN '17' THEN
          'Development in progress'
         WHEN '18' THEN
          'Development in progress'
         WHEN '19' THEN
          'Development In-Progress'
         WHEN '20' THEN
          'Development Completed'
         WHEN '21' THEN
          'Verified by Tech Lead'
         WHEN '22' THEN
          'QA in progress '
         WHEN '23' THEN
          'QA Completed'
         WHEN '24' THEN
          'QA in progress'
         WHEN '25' THEN
          'QA verified by tech lead' 
         WHEN '26' THEN
          'UAT Sent'
         WHEN '27' THEN
          'UAT Confirmed'
         WHEN '28' THEN
          'UAT Returned'
         WHEN '29' THEN
          'Production Success'
         WHEN '30' THEN
          'Release Sent'
         WHEN '31' THEN
          'Released (Live)'
         WHEN '32' THEN
          'Closed'
         ELSE
          'Unknown'
       END AS STATUS_NAME,
       
       m.SUBMITTEDDATE AS REQUESTED_DATE,
       c.TARGET_DATE   AS TARGET_DATE,
       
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

/* WHERE c.target_date >= :fromDate
   AND c.target_date < :toDatePlusOne*/
   where m.status not in  (0,32,8,11,12)
   
 ORDER BY m.SUBMITTEDDATE DESC";

                    //cmd.Parameters.Add("fromDate", OracleDbType.Date).Value = fromDate.Date;
                    //cmd.Parameters.Add("toDatePlusOne", OracleDbType.Date).Value = toDate.Date.AddDays(1);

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
    }
}