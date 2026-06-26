using CRF_TRACKER.App_Code;
using CRF_TRACKER.Models;
using Oracle.ManagedDataAccess.Client;
using Oracle.ManagedDataAccess.Types;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.IO;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using System.Text;
using System.Reflection;
using System.Diagnostics;
using CRF_TRACKER.Attributes;



namespace CRF_TRACKER.Controllers
{
    
    [RoleAuthorize("Client")]
    public class ClientController : Controller
    {
        // GET: Client

        static DataSet ds = null;
        OracleCommand com = new OracleCommand();

        public string conStr1;
        public string constr;
        OracleDataReader dr;
        public ActionResult ClientDashboard()
        {
            MaafinDBHelper mdh = new MaafinDBHelper();
            mdh.Connection();
            string constr = mdh.conStr1;

            int userId = Session["user_id"] != null
                ? Convert.ToInt32(Session["user_id"])
                : 0;

            int createdCount = 0;
            int rejectedCount = 0;
            int returnedCount = 0;

            using (OracleConnection con = new OracleConnection(constr))
            {
                con.Open();

                // 🔹 CREATED CRF (All CRFs created by this client)
                using (OracleCommand cmd = new OracleCommand(@"
            SELECT COUNT(*)
            FROM MAAF_INT_CRF_MASTERTBL
            WHERE SUBMITTEDBY = :user_id
        ", con))
                {
                    cmd.Parameters.Add("user_id", OracleDbType.Int32).Value = userId;
                    createdCount = Convert.ToInt32(cmd.ExecuteScalar());
                }

                // 🔹 REJECTED CRF (Out of created)
                using (OracleCommand cmd = new OracleCommand(@"
            SELECT COUNT(*)
            FROM MAAF_INT_CRF_MASTERTBL
            WHERE SUBMITTEDBY = :user_id
              AND STATUS IN (8,11,12)
        ", con))
                {
                    cmd.Parameters.Add("user_id", OracleDbType.Int32).Value = userId;
                    rejectedCount = Convert.ToInt32(cmd.ExecuteScalar());
                }

                // 🔹 RETURNED CRF (Out of created)
                using (OracleCommand cmd = new OracleCommand(@"
            SELECT COUNT(*)
            FROM MAAF_INT_CRF_MASTERTBL
            WHERE SUBMITTEDBY = :user_id
              AND STATUS IN (9,10,13,14)
        ", con))
                {
                    cmd.Parameters.Add("user_id", OracleDbType.Int32).Value = userId;
                    returnedCount = Convert.ToInt32(cmd.ExecuteScalar());
                }
            }

            // 🔹 ViewBags (only required ones)
            ViewBag.CRFCount = createdCount;
            ViewBag.Client_RejectedCount = rejectedCount;
            ViewBag.Client_ReturnedCount = returnedCount;

            return View();
        }



        public ActionResult BrsCreation()
        {
            ViewBag.Message = TempData["Message"]; // Pass TempData to ViewBag

            List<department> departmentList = new List<department>();
            List<SelectListItem> departmentTypes = new List<SelectListItem>();

            try
            {
                // Initialize database helper and open connection
                MaafinDBHelper mdh = new MaafinDBHelper();
                mdh.Connection();
                string constr = mdh.conStr1;

                using (OracleConnection con = new OracleConnection(constr))
                {
                    con.Open();

                    // SQL query to fetch departments
                    string query = "select distinct d.dep_id, d.dep_name\r\n  from employee_master em, department_mst d\r\n where em.branch_id = 0\r\n   and em.firm_id = 4\r\n   and em.status_id = 1\r\n   and em.department_id = d.dep_id\r\n ORDER BY d.dep_name ASC";
                    OracleCommand cmd = new OracleCommand(query, con);

                    using (OracleDataReader reader = cmd.ExecuteReader())
                    {
                        while   (reader.Read())
                        {
                            department dep = new department
                            {
                                dep_id = Convert.ToInt32(reader["dep_id"]),
                                dep_name = reader["dep_name"].ToString()
                            };

                            departmentList.Add(dep);

                            departmentTypes.Add(new SelectListItem
                            {
                                Text = dep.dep_name,
                                Value = dep.dep_id.ToString()
                            });
                        }
                    }

                    con.Close();
                }

                // Create a ViewModel or use ViewBag if you don't have one
                ViewBag.DepartmentTypes = departmentTypes;
            }
            catch (Exception ex)
            {
                TempData["Message"] = "Error fetching departments: " + ex.Message;
                ViewBag.DepartmentTypes = new List<SelectListItem>();
            }

            return View();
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

        [HttpGet]
        public ActionResult CRFProgress_Client()
        {
            List<SelectBrsTitle> moduleList = new List<SelectBrsTitle>();

            try
            {
                MaafinDBHelper mdh = new MaafinDBHelper();
                mdh.Connection();
                string constr = mdh.conStr1;

                var userId = Session["user_id"] != null ? Convert.ToInt32(Session["user_id"]) : 0;

                using (OracleConnection con = new OracleConnection(constr))
                {
                    con.Open();

                    // Updated query with ORDER BY
                    string query = @"SELECT DISTINCT module_id, module_title 
                             FROM MAAF_INT_CRF_MASTERTBL 
                             WHERE submittedby = :user_id
                             ORDER BY module_id DESC";

                    using (OracleCommand cmd = new OracleCommand(query, con))
                    {
                        cmd.Parameters.Add(new OracleParameter("user_id", userId));

                        using (OracleDataReader reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                moduleList.Add(new SelectBrsTitle
                                {
                                    Text = reader["module_title"].ToString(),
                                    Value = reader["module_id"].ToString()
                                });
                            }
                        }
                    }
                }
                return View(moduleList);
            }
            catch (Exception ex)
            {
                // Consider logging 'ex' here
                return View(new List<SelectBrsTitle>());
            }
        }


        [HttpGet]
        public ActionResult GetCRFProgressPartial_Client(int module_id)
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

            return PartialView("GetCRFProgressPartial_Client", model);
        }




        [HttpPost]
        public ActionResult Save_BRS(SaveBRSModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            ViewBag.Message = TempData["Message"];
            MaafinDBHelper mdh = new MaafinDBHelper();
            mdh.Connection();
            string constr = mdh.conStr1;

            var departmentID = Session["departmentId"] != null ? Convert.ToInt32(Session["departmentId"]) : 0;
            var userId = Session["user_id"] != null ? Convert.ToInt32(Session["user_id"].ToString()) : 0;
            string empname = Session["username"] as string;

            string fileName = null;
            byte[] fileBytes = null;
            string fileType = null;

            if (model.SupportingFile != null && model.SupportingFile.ContentLength > 0)
            {
                fileName = Path.GetFileName(model.SupportingFile.FileName);
                fileType = model.SupportingFile.ContentType;

                using (var binaryReader = new BinaryReader(model.SupportingFile.InputStream))
                {
                    fileBytes = binaryReader.ReadBytes(model.SupportingFile.ContentLength);
                }
            }

            using (OracleConnection con = new OracleConnection(constr))
            {
                con.Open();

                // 🔍 Step 1: Get REPORT_TO from login settings table
                int reportTo = 0;
                using (var getReportToCmd = con.CreateCommand())
                {
                    getReportToCmd.CommandText = @"
                SELECT REPORT_TO 
                FROM maaf_int_crf_loginsettings 
                WHERE SUB_DEPT = :deptId AND ROWNUM = 1";

                    getReportToCmd.Parameters.Add(":deptId", departmentID);

                    object result = getReportToCmd.ExecuteScalar();
                    if (result != null && result != DBNull.Value)
                    {
                        reportTo = Convert.ToInt32(result);
                    }
                }

                using (var trans = con.BeginTransaction())
                {
                    try
                    {
                        decimal newModuleId = 0;

                        // 📝 Insert into MAAF_INT_CRF_MASTERTBL including REPORT_TO
                        using (var cmd = con.CreateCommand())
                        {
                            cmd.Transaction = trans;
                            cmd.CommandText = @"
                        INSERT INTO MAAF_INT_CRF_MASTERTBL (
                            module_id, moduleType, ModuleName, department_id, RequirementDesc,
                            Priority, ExpectedDate, SupportingFilePath, SubmittedBy, SubmittedDate, 
                            Status, module_title, report_to
                        ) VALUES (
                            module_id.NEXTVAL, :moduleType, :moduleName, :departmentId, :requirement,
                            :priority, :expectedDate, '', :submittedBy, :submittedDate, 1, :module_title, :reportTo
                        )
                        RETURNING module_id INTO :newModuleId";

                            cmd.Parameters.Add(":moduleType", model.ModuleType);
                            cmd.Parameters.Add(":moduleName", model.ModuleName);
                            cmd.Parameters.Add(":departmentId", departmentID);
                            cmd.Parameters.Add(":requirement", model.requirement);
                            cmd.Parameters.Add(":priority", model.Priority);
                            cmd.Parameters.Add(":expectedDate", model.ExpectedDate);
                            cmd.Parameters.Add(":submittedBy", userId);
                            cmd.Parameters.Add(":submittedDate", DateTime.Now);
                            cmd.Parameters.Add(":module_title", model.CRFTitle);
                            cmd.Parameters.Add(":reportTo", reportTo); // ✅ Injecting reporting person
                            cmd.Parameters.Add(":newModuleId", OracleDbType.Decimal).Direction = ParameterDirection.Output;

                            cmd.ExecuteNonQuery();
                            newModuleId = ((OracleDecimal)cmd.Parameters[":newModuleId"].Value).Value;
                        }

                        // 💾 Save file as BLOB (if present)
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
                                cmdFile.Parameters.Add(":uploadedBy", userId);
                                cmdFile.Parameters.Add(":fileType", fileType);

                                cmdFile.ExecuteNonQuery();
                            }
                        }

                        trans.Commit();

                        TempData["Message"] = "BRS submitted successfully.";
                        TempData["Success"] = "Success";
                        return RedirectToAction("BrsCreation");
                    }
                    catch (Exception ex)
                    {
                        trans.Rollback();
                        TempData["Error"] = "An error occurred while saving the BRS: " + ex.Message;
                        return View(model);
                    }
                }
            }
        }




      

        [HttpGet]
        public ActionResult CreatedBRS(int? status = null)
        {
            MaafinDBHelper mdh = new MaafinDBHelper();
            mdh.Connection();
            string constr = mdh.conStr1;

            List<BRSViewModel> brsList = new List<BRSViewModel>();
            string query = "";
            string viewName = "CreatedBRS";

            int userId = Convert.ToInt32(Session["user_id"]);

            using (OracleConnection con = new OracleConnection(constr))
            {
                con.Open();

                using (OracleCommand cmd = con.CreateCommand())
                {
                 
                    if (status == 8)
                    {
                        query = @"
                    SELECT 
                        m.module_id, m.ModuleType, m.ModuleName, m.department_id,
                        m.RequirementDesc, m.Priority, m.ExpectedDate,
                        m.SubmittedBy, m.SubmittedDate, m.Status, m.module_title,
                        f.FilePath, f.file_type, f.UploadedDate
                    FROM MAAF_INT_CRF_MASTERTBL m
                    LEFT JOIN Maaf_int_CRF_Module_Files f
                        ON m.module_id = f.module_id
                    WHERE m.Status IN (8, 11, 12)
                      AND m.SubmittedBy = :userId
                    ORDER BY m.SubmittedDate DESC";

                        viewName = "RejectedView";
                    }

                    else if (status == 9)
                    {
                        query = @"
                    SELECT 
                        m.module_id, m.ModuleType, m.ModuleName, m.department_id,
                        m.RequirementDesc, m.Priority, m.ExpectedDate,
                        m.SubmittedBy, m.SubmittedDate, m.Status, m.module_title,
                        f.FilePath, f.file_type, f.UploadedDate
                    FROM MAAF_INT_CRF_MASTERTBL m
                    LEFT JOIN Maaf_int_CRF_Module_Files f
                        ON m.module_id = f.module_id
                    WHERE m.Status IN (9, 10, 13, 14)
                      AND m.SubmittedBy = :userId
                    ORDER BY m.SubmittedDate DESC";

                        viewName = "ReturnedView";
                    }

                    else
                    {
                        query = @"
                    SELECT 
                        m.module_id, m.ModuleType, m.ModuleName, m.department_id,
                        m.RequirementDesc, m.Priority, m.ExpectedDate,
                        m.SubmittedBy, m.SubmittedDate, m.Status, m.module_title,
                        f.FilePath, f.file_type, f.UploadedDate
                    FROM MAAF_INT_CRF_MASTERTBL m
                    LEFT JOIN Maaf_int_CRF_Module_Files f
                        ON m.module_id = f.module_id
                    WHERE m.SubmittedBy = :userId
                    ORDER BY m.SubmittedDate DESC";

                        viewName = "CreatedBRS";
                    }

                    cmd.CommandText = query;
                    cmd.Parameters.Add(new OracleParameter("userId", userId));

                    using (OracleDataReader reader = cmd.ExecuteReader())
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
                                ExpectedDate = reader["ExpectedDate"] == DBNull.Value
                                    ? (DateTime?)null
                                    : Convert.ToDateTime(reader["ExpectedDate"]),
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



        //[HttpGet]
        //public ActionResult ViewBRS()
        //{
        //    MaafinDbHelper mdh = new MaafinDbHelper();
        //    mdh.Connection();
        //    string constr = mdh.conStr1;

        //    List<BRSViewModel> brsList = new List<BRSViewModel>();

        //    using (OracleConnection con = new OracleConnection(constr))
        //    {
        //        con.Open();
        //        using (var cmd = con.CreateCommand())
        //        {
        //            // Join the main module table with files to get related file info (if any)
        //            cmd.CommandText = @"
        //        SELECT 
        //            m.ModuleID, m.ModuleType, m.ModuleName, m.department_id, m.RequirementDesc,
        //            m.Priority, m.ExpectedDate, m.SubmittedBy, m.SubmittedDate, m.Status,
        //            f.FilePath, f.file_type, f.UploadedDate
        //        FROM CRF_Module_Approval m
        //        LEFT JOIN Maaf_int_CRF_Module_Files f ON m.ModuleID = f.ModuleID
        //        ORDER BY m.SubmittedDate DESC";

        //            using (var reader = cmd.ExecuteReader())
        //            {
        //                while (reader.Read())
        //                {
        //                    brsList.Add(new BRSViewModel
        //                    {
        //                        ModuleID = reader.GetDecimal(reader.GetOrdinal("ModuleID")),
        //                        ModuleType = reader.GetString(reader.GetOrdinal("ModuleType")),
        //                        ModuleName = reader.GetString(reader.GetOrdinal("ModuleName")),
        //                        DepartmentId = reader.GetInt32(reader.GetOrdinal("department_id")),
        //                        RequirementDesc = reader.GetString(reader.GetOrdinal("RequirementDesc")),
        //                        Priority = reader.GetString(reader.GetOrdinal("Priority")),
        //                        ExpectedDate = reader.GetDateTime(reader.GetOrdinal("ExpectedDate")),
        //                        SubmittedBy = reader.GetInt32(reader.GetOrdinal("SubmittedBy")),
        //                        SubmittedDate = reader.GetDateTime(reader.GetOrdinal("SubmittedDate")),
        //                        Status = reader.GetInt32(reader.GetOrdinal("Status")),
        //                        FilePath = reader.IsDBNull(reader.GetOrdinal("FilePath")) ? null : reader.GetString(reader.GetOrdinal("FilePath")),
        //                        FileType = reader.IsDBNull(reader.GetOrdinal("file_type")) ? null : reader.GetString(reader.GetOrdinal("file_type")),
        //                        FileUploadedDate = reader.IsDBNull(reader.GetOrdinal("UploadedDate")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("UploadedDate"))
        //                    });
        //                }
        //            }
        //        }
        //    }

        //    return View(brsList);
        //}

        [HttpGet]
        public ActionResult UATDetailsForClient()
        {
            List<UATInsertDto> userUATList = new List<UATInsertDto>();

            try
            {
                if (Session["user_id"] == null)
                {
                    TempData["Error"] = "User session expired.";
                    return RedirectToAction("Login", "Account");
                }

                int currentUserId;
                if (!int.TryParse(Session["user_id"].ToString(), out currentUserId))
                {
                    TempData["Error"] = "Invalid user session.";
                    return RedirectToAction("Login", "Account");
                }


                MaafinDBHelper mdh = new MaafinDBHelper();
                mdh.Connection();
                string constr = mdh.conStr1;

                using (OracleConnection con = new OracleConnection(constr))
                {
                    con.Open();

                    using (OracleCommand cmd = con.CreateCommand())
                    {
                        cmd.BindByName = true;

                        cmd.CommandText = @"
                    SELECT 
                        UAT_ID,
                        MODULE_ID,
                        MODULENAME,
                        MODULE_TITLE,
                        MODREQ_DT,
                        DEVELOPER,
                        UAT_SENT_TO,
                        UAT_DEFAULT_SENT,
                        UAT_STATUS,
                        PROJECT_LINK,
                        CREDENTIALS,
                        UAT_DESCRIPTION,
                        UAT_CLIENT_REPORT,   
                        UAT_CLIENT_DESCR 
                    FROM 
                        maaf_int_crf_UATDetails
                    WHERE 
                        uat_sent_to = :user_id
                        AND UAT_STATUS IN (1, 2)
                    ORDER BY UAT_ID DESC";

                        cmd.Parameters.Add(new OracleParameter("user_id", currentUserId));

                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                userUATList.Add(new UATInsertDto
                                {
                                    UAT_ID = Convert.ToInt32(reader["UAT_ID"]),
                                    Module_id = Convert.ToInt32(reader["MODULE_ID"]),
                                    Modulename = reader["MODULENAME"]?.ToString(),
                                    Module_Title = reader["MODULE_TITLE"]?.ToString(),
                                    Modreq_dt = reader["MODREQ_DT"] == DBNull.Value
                                    ? (DateTime?)null
                                    : Convert.ToDateTime(reader["MODREQ_DT"]),
                                    Developer = Convert.ToInt32(reader["DEVELOPER"]),
                                    UAT_Sent_To = Convert.ToInt32(reader["UAT_SENT_TO"]),
                                    UAT_Default_Sent = reader["UAT_DEFAULT_SENT"]?.ToString(),
                                    UAT_Status = Convert.ToInt32(reader["UAT_STATUS"]),
                                    Project_Link = reader["PROJECT_LINK"]?.ToString(),
                                    Credentials = reader["CREDENTIALS"]?.ToString(),
                                    UAT_Description = reader["UAT_DESCRIPTION"]?.ToString(),
                                    UAT_CLIENT_REPORT = reader["UAT_CLIENT_REPORT"]?.ToString(),
                                    UAT_CLIENT_DESCR = reader["UAT_CLIENT_DESCR"]?.ToString()
                                });
                            }
                        }
                    }
                }

                return View("UATDetailsForClient", userUATList); // Return the data to view
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Error fetching UAT details: " + ex.Message;
                return RedirectToAction("ClientDashboard", "Client");
            }
        }

        //[HttpPost]
        //public ActionResult SentUAT_ToDeveloper(UATInsertDto dto)
        //{
        //    try
        //    {
        //        MaafinDBHelper mdh = new MaafinDBHelper();
        //        mdh.Connection();
        //        string constr = mdh.conStr1;

        //        using (OracleConnection con = new OracleConnection(constr))
        //        {
        //            con.Open();
        //            using (var trans = con.BeginTransaction())
        //            {
        //                using (var cmd = con.CreateCommand())
        //                {
        //                    cmd.Transaction = trans;

        //                    // First update: set client report and description
        //                    cmd.CommandText = @"
        //                UPDATE MAAF_INT_CRF_UATDETAILS
        //                SET 
        //                    uat_client_report = :clientReport,
        //                    uat_client_descr = :clientDescr
        //                WHERE UAT_ID = :uatId";

        //                    cmd.Parameters.Add(":clientReport", OracleDbType.Varchar2).Value = dto.UAT_CLIENT_REPORT;
        //                    cmd.Parameters.Add(":clientDescr", OracleDbType.Varchar2).Value = dto.UAT_CLIENT_DESCR;
        //                    cmd.Parameters.Add(":uatId", OracleDbType.Int32).Value = dto.UAT_ID;

        //                    cmd.ExecuteNonQuery();

        //                    // Clear parameters for next command
        //                    cmd.Parameters.Clear();

        //                    // Second update: set uat_status = 2 for this UAT_ID
        //                    cmd.CommandText = @"
        //                UPDATE MAAF_INT_CRF_UATDETAILS
        //                SET uat_status = 2
        //                WHERE UAT_ID = :uatId";

        //                    cmd.Parameters.Add(":uatId", OracleDbType.Int32).Value = dto.UAT_ID;

        //                    cmd.ExecuteNonQuery();
        //                    cmd.Parameters.Clear();

        //                    // 🔍 Third update: update CRF Master status based on UAT_Client_Report
        //                    cmd.CommandText = @"
        //                UPDATE MAAF_INT_CRF_MASTERTBL
        //                SET status = CASE 
        //                                WHEN :clientReport = 'Confirmed' THEN 27
        //                                WHEN :clientReport = 'Reported Problem' THEN 28
        //                                ELSE status
        //                             END
        //                WHERE module_id = :moduleId";

        //                    cmd.Parameters.Add(":clientReport", OracleDbType.Varchar2).Value = dto.UAT_CLIENT_REPORT;
        //                    cmd.Parameters.Add(":moduleId", OracleDbType.Int32).Value = dto.MODULE_ID; // make sure dto has Module_Id

        //                    cmd.ExecuteNonQuery();

        //                    trans.Commit();
        //                }
        //            }
        //        }

        //        TempData["SuccessUAT"] = true;
        //        return RedirectToAction("UATDetailsForClient");
        //    }
        //    catch (Exception ex)
        //    {
        //        TempData["Error"] = "Error inserting UAT details: " + ex.Message;
        //        return RedirectToAction("UATDetailsForClient");
        //    }
        //}
        [HttpGet]
        
        [RoleAuthorize("Client")]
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



        [HttpPost]
        public ActionResult SentUAT_ToDeveloper(FormCollection form)
        {
            try
            {
                int uatId = Convert.ToInt32(form["UAT_ID"]);
                int moduleId = Convert.ToInt32(form["MODULE_ID"]);
                string clientReport = form["UAT_CLIENT_REPORT"]?.Trim();
                string clientDescr = form["UAT_CLIENT_DESCR"]?.Trim();

                MaafinDBHelper mdh = new MaafinDBHelper();
                mdh.Connection();
                string constr = mdh.conStr1;

                using (OracleConnection con = new OracleConnection(constr))
                {
                    con.Open();
                    using (var trans = con.BeginTransaction())
                    {
                        using (var cmd = con.CreateCommand())
                        {
                            cmd.Transaction = trans;

                            // 1. Update client report & description
                            cmd.CommandText = @"
                        UPDATE MAAF_INT_CRF_UATDETAILS
                        SET 
                           uat_client_report = :clientReport,
                           uat_client_descr = :clientDescr,
                           CLIENT_UAT_DT = SYSDATE
                        WHERE UAT_ID = :uatId";

                            cmd.Parameters.Add(":clientReport", OracleDbType.Varchar2).Value = clientReport;
                            cmd.Parameters.Add(":clientDescr", OracleDbType.Varchar2).Value = clientDescr;
                            cmd.Parameters.Add(":uatId", OracleDbType.Int32).Value = uatId;

                            cmd.ExecuteNonQuery();
                            cmd.Parameters.Clear();

                            // 2. Update UAT status to 2
                            cmd.CommandText = @"
                        UPDATE MAAF_INT_CRF_UATDETAILS
                        SET uat_status = 2
                        WHERE UAT_ID = :uatId";

                            cmd.Parameters.Add(":uatId", OracleDbType.Int32).Value = uatId;

                            cmd.ExecuteNonQuery();
                            cmd.Parameters.Clear();

                            // 3. Decide new status in C# based on clientReport
                            int newStatus = 0;
                            if (clientReport == "Confirmed")
                                newStatus = 27;
                            else if (clientReport == "Reported Problem")
                                newStatus = 28;

                            if (newStatus > 0)
                            {
                                cmd.CommandText = @"
                            UPDATE MAAF_INT_CRF_MASTERTBL
                            SET status = :status
                            WHERE module_id = :moduleId";

                                cmd.Parameters.Add(":status", OracleDbType.Int32).Value = newStatus;
                                cmd.Parameters.Add(":moduleId", OracleDbType.Int32).Value = moduleId;

                                cmd.ExecuteNonQuery();
                                cmd.Parameters.Clear();
                            }

                            trans.Commit();
                        }
                    }
                }

                TempData["SuccessUAT"] = true;
                return RedirectToAction("UATDetailsForClient");
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Error inserting UAT details: " + ex.Message;
                return RedirectToAction("UATDetailsForClient");
            }
        }


        [HttpGet]
        public ActionResult GetLiveModuleDetails()
        {
            List<ReleasedModuleDetails> liveModules = new List<ReleasedModuleDetails>();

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
                        P.RELEASE_VER_DT,
                        U.UAT_SENT_DT,
                        U.CLIENT_UAT_DT,
                        U.UAT_STATUS,
                        M.STATUS 
                    FROM MAAF_INT_CRF_PRODDETAILS P
                    LEFT JOIN MAAF_INT_CRF_UATDETAILS U ON P.UAT_ID = U.UAT_ID
                    LEFT JOIN MAAF_INT_CRF_MASTERTBL M ON P.MODULE_ID = M.MODULE_ID
                    WHERE U.UAT_STATUS IN (5,6)
                      AND P.PROD_STATUS IN (3,4)
                      AND M.STATUS IN (31,32)
                      AND M.SUBMITTEDBY = :USER_ID
                    ORDER BY P.PROD_DT DESC";

                        cmd.Parameters.Add(":USER_ID", OracleDbType.Int32).Value = userId;

                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                liveModules.Add(new ReleasedModuleDetails
                                {
                                    ProdId = reader["PROD_ID"] != DBNull.Value ? Convert.ToInt32(reader["PROD_ID"]) : 0,
                                    UatId = reader["UAT_ID"] != DBNull.Value ? Convert.ToInt32(reader["UAT_ID"]) : 0,
                                    ModuleId = reader["MODULE_ID"] != DBNull.Value ? Convert.ToInt32(reader["MODULE_ID"]) : 0,
                                    ModuleTitle = reader["MODULE_TITLE"]?.ToString(),
                                    ModuleName = reader["MODULENAME"]?.ToString(),
                                    ProductDescr = reader["PRODUCT_DESCR"]?.ToString(),
                                    ProdStatus = reader["PROD_STATUS"]?.ToString(),
                                    ProdDate = reader["PROD_DT"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["PROD_DT"]),
                                    ReleaseVerificationDate = reader["RELEASE_VER_DT"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["RELEASE_VER_DT"]),

                                    UatSentDate = reader["UAT_SENT_DT"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["UAT_SENT_DT"]),
                                    ClientUatDate = reader["CLIENT_UAT_DT"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["CLIENT_UAT_DT"]),
                                    UATStatus = reader["UAT_STATUS"]?.ToString(),
                                    MasterStatus = reader["STATUS"]?.ToString()
                                });
                            }
                        }
                    }
                }

                return View(liveModules);
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Error fetching live module details: " + ex.Message;
                return RedirectToAction("GetLiveModuleDetails");
            }
        }
        [HttpGet]
        [RoleAuthorize("Client")]
        public ActionResult ReturnedCRF_Client()
        {
            int userId = Convert.ToInt32(Session["user_id"]);
            List<SelectListItem> list = new List<SelectListItem>();

            MaafinDBHelper mdh = new MaafinDBHelper();
            mdh.Connection();

            using (OracleConnection con = new OracleConnection(mdh.conStr1))
            {
                con.Open();

                using (OracleCommand cmd = con.CreateCommand())
                {
                    cmd.BindByName = true;
                    cmd.CommandText = @"
                SELECT module_id, module_title
                FROM MAAF_INT_CRF_MASTERTBL
                WHERE submittedby = :p_submittedby
                  AND status IN (9,10,13,14)
                ORDER BY submitteddate DESC";

                    cmd.Parameters.Add("p_submittedby", OracleDbType.Int32).Value = userId;

                    using (OracleDataReader r = cmd.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            list.Add(new SelectListItem
                            {
                                Value = r["module_id"].ToString(),
                                Text = r["module_title"].ToString()
                            });
                        }
                    }
                }
            }

            return View(list); // ✅ matches view
        }


        [HttpGet]
        [RoleAuthorize("Client")]
        public ActionResult EditReturnedCRF(int moduleId)
        {
            ModifyReturnedCRFModel model = new ModifyReturnedCRFModel();

            MaafinDBHelper mdh = new MaafinDBHelper();
            mdh.Connection();

            using (OracleConnection con = new OracleConnection(mdh.conStr1))
            {
                con.Open();

                string sql = @"
        SELECT 
            m.module_id,
            m.modulename,
            d.dep_name,
            m.requirementdesc,
            m.priority,
            m.expecteddate,
            f.file_type,

            r.coord_remarks,
            r.tech_remarks,
            a.cfo_remarks,
            a.ceo_remarks

        FROM MAAF_INT_CRF_MASTERTBL m

        LEFT JOIN department_mst d
               ON m.department_id = d.dep_id

        LEFT JOIN maaf_int_crf_module_files f
               ON m.module_id = f.module_id

        LEFT JOIN MAAF_INT_CRF_RECOMMEND r
               ON m.module_id = r.module_id

        LEFT JOIN MAAF_INT_CRF_APPROVAL a
               ON m.module_id = a.module_id

        WHERE m.module_id = :mid";

                using (OracleCommand cmd = new OracleCommand(sql, con))
                {
                    cmd.BindByName = true;
                    cmd.Parameters.Add("mid", OracleDbType.Int32).Value = moduleId;

                    using (OracleDataReader r = cmd.ExecuteReader())
                    {
                        if (r.Read())
                        {
                            model.Module_Id = moduleId;
                            model.ModuleName = r["modulename"]?.ToString();
                            model.DepartmentName = r["dep_name"]?.ToString();
                            model.RequirementDesc = r["requirementdesc"]?.ToString();
                            model.Priority = r["priority"]?.ToString();

                            model.ExpectedDate = r["expecteddate"] == DBNull.Value
                                ? (DateTime?)null
                                : Convert.ToDateTime(r["expecteddate"]);

                            model.HasFile = r["file_type"] != DBNull.Value;

                           
                            string coordRemark = r["coord_remarks"] == DBNull.Value ? null : r["coord_remarks"].ToString();
                            string techRemark = r["tech_remarks"] == DBNull.Value ? null : r["tech_remarks"].ToString();
                            string cfoRemark = r["cfo_remarks"] == DBNull.Value ? null : r["cfo_remarks"].ToString();
                            string ceoRemark = r["ceo_remarks"] == DBNull.Value ? null : r["ceo_remarks"].ToString();

                            
                            model.ReturnRemark =
                                   ceoRemark
                                ?? cfoRemark
                                ?? techRemark
                                ?? coordRemark;
                        }
                    }
                }
            }

            return PartialView("_EditReturnedCRF", model);
        }

        [HttpPost]
        [RoleAuthorize("Client")]
        public ActionResult ModifyReturnedCRF(ModifyReturnedCRFModel model)
        {
            try
            {
                MaafinDBHelper mdh = new MaafinDBHelper();
                mdh.Connection();

                using (OracleConnection con = new OracleConnection(mdh.conStr1))
                {
                    con.Open();

                    using (OracleTransaction trans = con.BeginTransaction())
                    {
                        try
                        {
                            // 🔹 UPDATE CRF
                            using (OracleCommand cmd = con.CreateCommand())
                            {
                                cmd.BindByName = true;
                                cmd.Transaction = trans;

                                cmd.CommandText = @"
                            UPDATE MAAF_INT_CRF_MASTERTBL
                            SET requirementdesc = :req,
                                priority        = :priority,
                                expecteddate    = :expdate,
                                status          = 1,
                                submitteddate   = SYSDATE
                            WHERE module_id   = :mid";

                                cmd.Parameters.Add("req", OracleDbType.Varchar2)
                                    .Value = model.RequirementDesc ?? (object)DBNull.Value;

                                cmd.Parameters.Add("priority", OracleDbType.Varchar2)
                                    .Value = model.Priority ?? (object)DBNull.Value;

                                cmd.Parameters.Add("expdate", OracleDbType.Date)
                                    .Value = model.ExpectedDate ?? (object)DBNull.Value;

                                cmd.Parameters.Add("mid", OracleDbType.Int32)
                                    .Value = model.Module_Id;

                                cmd.ExecuteNonQuery();
                            }

                            // 🔹 FILE REPLACE (OPTIONAL)
                            if (model.UploadedFile != null && model.UploadedFile.ContentLength > 0)
                            {
                                byte[] fileBytes;
                                using (BinaryReader br = new BinaryReader(model.UploadedFile.InputStream))
                                {
                                    fileBytes = br.ReadBytes(model.UploadedFile.ContentLength);
                                }

                                using (OracleCommand fcmd = con.CreateCommand())
                                {
                                    fcmd.BindByName = true;
                                    fcmd.Transaction = trans;

                                    // delete old file
                                    fcmd.CommandText =
                                        "DELETE FROM Maaf_int_CRF_Module_Files WHERE module_id = :mid";
                                    fcmd.Parameters.Add("mid", OracleDbType.Int32)
                                        .Value = model.Module_Id;
                                    fcmd.ExecuteNonQuery();

                                    fcmd.Parameters.Clear();

                                    // insert new file
                                    fcmd.CommandText = @"
                                INSERT INTO Maaf_int_CRF_Module_Files
                                    (module_id, file_data, file_type, uploadeddate)
                                VALUES
                                    (:mid, :filedata, :filetype, SYSDATE)";

                                    fcmd.Parameters.Add("mid", OracleDbType.Int32)
                                        .Value = model.Module_Id;

                                    fcmd.Parameters.Add("filedata", OracleDbType.Blob)
                                        .Value = fileBytes;

                                    fcmd.Parameters.Add("filetype", OracleDbType.Varchar2)
                                        .Value = model.UploadedFile.ContentType;

                                    fcmd.ExecuteNonQuery();
                                }
                            }

                            trans.Commit();
                        }
                        catch
                        {
                            trans.Rollback();
                            throw;
                        }
                    }
                }

                TempData["Success"] = "CRF resubmitted successfully.";
                return RedirectToAction("ReturnedCRF_Client");
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
                return RedirectToAction("ReturnedCRF_Client");
            }
        }



        [HttpPost]
        public ActionResult MarkCRFForModuleClose(int moduleId)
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
                            
                            using (var updateUATCmd = con.CreateCommand())
                            {
                                updateUATCmd.Transaction = trans;
                                updateUATCmd.CommandText = @"
                            UPDATE MAAF_INT_CRF_UATDETAILS
                            SET UAT_STATUS = 6
                            WHERE MODULE_ID = :MODULE_ID";

                                updateUATCmd.Parameters.Add(":MODULE_ID", OracleDbType.Int32).Value = moduleId;
                                updateUATCmd.ExecuteNonQuery();
                            }

                           
                            using (var updateProdCmd = con.CreateCommand())
                            {
                                updateProdCmd.Transaction = trans;
                                updateProdCmd.CommandText = @"
                            UPDATE MAAF_INT_CRF_PRODDETAILS
                            SET PROD_STATUS = 4,
                                CRF_CLOSE_DT = SYSDATE
                            WHERE MODULE_ID = :MODULE_ID";

                                updateProdCmd.Parameters.Add(":MODULE_ID", OracleDbType.Int32).Value = moduleId;
                                updateProdCmd.ExecuteNonQuery();
                            }

                           
                            using (var updateMasterCmd = con.CreateCommand())
                            {
                                updateMasterCmd.Transaction = trans;
                                updateMasterCmd.CommandText = @"
                            UPDATE MAAF_INT_CRF_MASTERTBL
                            SET STATUS = 32
                            WHERE MODULE_ID = :MODULE_ID";

                                updateMasterCmd.Parameters.Add(":MODULE_ID", OracleDbType.Int32).Value = moduleId;
                                updateMasterCmd.ExecuteNonQuery();
                            }

                         
                            string moduleName = null;

                            using (var getModuleCmd = con.CreateCommand())
                            {
                                getModuleCmd.Transaction = trans;
                                getModuleCmd.CommandText = @"
                            SELECT modulename
                            FROM MAAF_INT_CRF_MASTERTBL
                            WHERE module_id = :MODULE_ID
                              AND moduletype = 'New'";

                                getModuleCmd.Parameters.Add(":MODULE_ID", OracleDbType.Int32).Value = moduleId;

                                using (OracleDataReader r = getModuleCmd.ExecuteReader())
                                {
                                    if (r.Read())
                                    {
                                        moduleName = r["modulename"].ToString();
                                    }
                                }
                            }

                          
                            if (!string.IsNullOrEmpty(moduleName))
                            {
                                using (var insertModuleCmd = con.CreateCommand())
                                {
                                    insertModuleCmd.Transaction = trans;
                                    insertModuleCmd.CommandText = @"
                                INSERT INTO MAAF_INT_CRF_MODULE_MASTER
                                    (MODULEID, MODULE_NAME, STATUS)
                                VALUES
                                    (:MODULEID, :MODULE_NAME, 'Active')";

                                    insertModuleCmd.Parameters.Add(":MODULEID", OracleDbType.Int32).Value = moduleId;
                                    insertModuleCmd.Parameters.Add(":MODULE_NAME", OracleDbType.Varchar2).Value = moduleName;

                                    insertModuleCmd.ExecuteNonQuery();
                                }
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

            return RedirectToAction("GetLiveModuleDetails");
        }



        public ActionResult clear()
        {
            return RedirectToAction("BrsCreation");
        }

    }
}