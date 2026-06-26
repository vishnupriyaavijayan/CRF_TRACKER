using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using System.Web.Security;
using CRF_TRACKER.App_Code;
using CRF_TRACKER.Models;
using Oracle.ManagedDataAccess.Client;

namespace CRF_TRACKER.Controllers
{
    public class LoginController : Controller
    {
        public string constr;
     
        // GET: Login
        public ActionResult Login()
        {
            return View();
        }

        [HttpPost]
        public ActionResult Login(LoginModel t)
        {
            MaafinDBHelper mdh = new MaafinDBHelper();
            mdh.Connection();
            constr = mdh.conStr1;

            using (OracleConnection con = new OracleConnection(constr))
            {
                // 1. Verify User Credentials
                string check = "select count(*) from logininternal l where l.emp_code = :userid and l.password_int = :pass";
                OracleCommand com = new OracleCommand(check, con);
                com.Parameters.Add("userid", t.Userid);
                com.Parameters.Add("pass", t.PassWord);

                con.Open();
                int temp = Convert.ToInt32(com.ExecuteScalar().ToString());

                if (temp == 1)
                {
                    // 2. Fetch Detailed Employee Info
                    string empQuery = @"
                        SELECT b.branch_name, b.branch_id, e.emp_name, p.post_name, p.post_id,
                               e.emp_code, e.department_id, m.dep_name, e.status_id, e.firm_id
                        FROM employee_master e
                        JOIN branch_master b ON e.branch_id = b.branch_id
                        JOIN post_mst p ON p.post_id = e.post_id
                        JOIN department_mst m ON m.dep_id = e.department_id
                        WHERE e.status_id in 1 
                          AND e.branch_id = 0 
                          AND e.firm_id = 4 
                          AND e.emp_code = :empcode";

                    OracleCommand empCmd = new OracleCommand(empQuery, con);
                    empCmd.Parameters.Add("empcode", t.Userid);
                    OracleDataAdapter ada = new OracleDataAdapter(empCmd);
                    DataTable dt = new DataTable();
                    ada.Fill(dt);

                    var abc = dt.Rows.Count;

                    if (dt.Rows.Count > 0)
                    {
                        DataRow row = dt.Rows[0];
                        string empcode = row["emp_code"].ToString();
                        string postId = row["post_id"].ToString();
                        string departmentID = row["department_id"].ToString();

                        // --- SET CORE SESSION DATA ---
                        Session["user_id"] = empcode;
                        Session["departmentId"] = departmentID;
                        Session["username"] = row["emp_name"].ToString();
                        Session["Post"] = row["post_name"].ToString();
                        Session["post_id"] = postId;
                        Session["branch_id"] = row["branch_id"].ToString();

                        // --- SET ROLE-BASED AUTHORIZATION (THE KEY) ---
                        // This logic maps PostIDs to Role strings used by [RoleAuthorize]

                        if (postId == "696")
                        {
                            Session["role"] = "CEO";
                            return RedirectToAction("CEO_Dashboard", "CEO");
                        }
                        else if (postId == "318")
                        {
                            Session["role"] = "CFO";
                            return RedirectToAction("CFO_Dashboard", "CFO");
                        }
                        else if (postId == "975")
                        {
                            Session["role"] = "CTO";
                            return RedirectToAction("CTO_Dashboard", "CTO");
                        }
                        else if (postId == "886")
                        {
                            Session["role"] = "Techlead";
                            return RedirectToAction("Techlead_Dashboard", "Techlead");
                        }
                        else if (postId == "520")
                        {
                            Session["role"] = "Coordinator";
                            return RedirectToAction("coord_Dashboard", "Coordinator");
                        }
                        else if (departmentID == "738")
                        {
                            Session["role"] = "Developer";
                            return RedirectToAction("Developer_Dashboard", "Developer");
                        }

                        // Check for Business Head Role
                        string reportToQuery = "SELECT COUNT(*) FROM maaf_int_crf_loginsettings WHERE REPORT_TO = :empcode";
                        OracleCommand reportToCmd = new OracleCommand(reportToQuery, con);
                        reportToCmd.Parameters.Add("empcode", empcode);
                        int isBH = Convert.ToInt32(reportToCmd.ExecuteScalar());

                        if (isBH > 0)
                        {
                            Session["role"] = "Businesshead";
                            return RedirectToAction("BH_Dashboard", "Businesshead");
                        }

                        // Default Role
                        Session["role"] = "Client";
                        return RedirectToAction("ClientDashboard", "Client");
                    }
                }
            }

            TempData["Error"] = "Invalid username or password.";
            return RedirectToAction("Login", "Login");
        }

        public ActionResult Logout()
        {
            FormsAuthentication.SignOut();
            Session.Clear();
            Session.Abandon();
            return RedirectToAction("Login", "Login");
        }
    }
}