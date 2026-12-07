using Entities;
using Entities.Enums;
using Microsoft.AspNetCore.Mvc;
using ProxiioApp.Filters.ActionFilters;
using Rotativa.AspNetCore;
using ServiceContracts;
using ServiceContracts.DTO.Comunities;
using ServiceContracts.DTO.Posts;
using ServiceContracts.DTO.Reports;
using ServiceContracts.DTO.Signals;
using ServiceContracts.DTO.Users;
using System.Data;
using System.Globalization;
using System.Net;

namespace CRUDCoursesApp.Controllers
{
    public class AdminController : Controller
    {

        private readonly IUsersService _usersService;
        
        private readonly IPostsService _postsService;

        private readonly IComunityMembersService _comunityMembersService;
        private readonly IComunitiesService _comunitiesService;
        private readonly IReportsService _reportsService;
        private readonly ISignalsService _signalsService;

        private readonly ILogger<AdminController> _logger;

        public AdminController(
            IUsersService usersService,
            IComunitiesService comunitiesService,
            IComunityMembersService communityMembersService,
            IPostsService postsService,
            IReportsService reportsService,
            ISignalsService signalsService,
            ILogger<AdminController> logger


            )
        {
            _usersService = usersService;
            _comunitiesService = comunitiesService;
            _postsService = postsService;
            _comunityMembersService = communityMembersService;
            _reportsService = reportsService;
            _signalsService = signalsService;
            _logger = logger;

        }

        // safe setter for TempData to avoid NullReference during unit tests
        private void SafeSetTempData(string key, string? value)
        {
            if (TempData != null && value != null)
            {
                TempData[key] = value;
            }
        }


        [HttpGet]
        [Route("admin")]
        public async Task<IActionResult> Index()
        {
            _logger.LogInformation("[+][GET] Admin dashboard page reached.");
            _logger.LogInformation("[+][GET] Admin dashboard received queries: (aucun).");

            // Fill the quick stats informations
            ViewBag.TotalUserCounts = await _usersService.GetAllUsersCount();
            ViewBag.TotalComunitiesCounts = await _comunitiesService.GetAllComunitiesCount();
            ViewBag.TotalPostsCounts = await _postsService.GetAllPostsCount();
            ViewBag.TotalSignalsCounts = (await _signalsService.GetAllSignals()).Count;
            ViewBag.TotalReportsCounts = (await _reportsService.GetAllReports()).Count;
            return View();
        }

        #region UserActionsMethod

        [HttpGet]
        [Route("admin/users/view")]
        [TypeFilter(typeof(UsersListActionFilter))]
        public async Task<IActionResult> DisplayUsers([FromQuery] string searchBy, [FromQuery] string searchString, [FromQuery] string sortBy = nameof(UserResponse.Name), [FromQuery] SortOption sortOption = SortOption.ASC)
        {
            _logger.LogInformation("[+][GET] Admin display users page reached.");
            _logger.LogInformation($"[+][GET] Admin display users received queries : SearchBy:{searchBy}, SearchString:{searchString}, SortBy:{sortBy}, SortOption:{sortOption.ToString()}");
            ViewBag.SearchFields = new Dictionary<string, string>()
            {
                {nameof(UserResponse.Name), "User Name"},
                {nameof(UserResponse.Email), "User Email"},
                {nameof(UserResponse.Role), "User Role"},
                 {nameof(UserResponse.UserState), "User State"},
                {nameof(UserResponse.DateOfBirth), "Date of Birth"}
            };


            ViewBag.ExportingOptions = new List<string>()
            {
                    "ExportToPDF",
                    "ExportToCSV",
                    "ExportToEXCEL",
            };

            // Search and filter
            List<UserResponse> allFilteredResponses = await _usersService.GetFilteredUsers(searchBy, searchString);
            ViewBag.CurrentSearchBy = searchBy;
            ViewBag.CurrentSearchString = searchString;


            // Sort
            List<UserResponse> sortedUserResponses = await _usersService.GetSortedUsers(allFilteredResponses, sortBy, sortOption);
            ViewBag.CurrentSortBy = sortBy;
            ViewBag.CurrentSortOrder = sortOption.ToString();


            return View("User/DisplayUsers", sortedUserResponses);
        }


        [HttpGet]
        [Route("admin/users/view/{UserId:guid}")]
        public async Task<IActionResult> DisplaySpecificUser([FromRoute] Guid UserId)
        {
            _logger.LogInformation("[+][GET] Admin display specific user page reached.");
            _logger.LogInformation($"[+][GET] Admin display specific user received queries : UserId:{UserId}");

            try
            {
                UserResponse? matchingUserResponse = await _usersService.GetUserById(UserId);
                if (matchingUserResponse is null)
                    return NotFound();
                return View("User/DisplaySpecificUser", matchingUserResponse);
            }
            catch (ArgumentNullException ex) {
                _logger.LogError("[-] {Error}", ex.Message);
                ViewBag.ErrorMessage = ex.Message;
            }

            return View("User/DisplaySpecificUser");
        }


        [HttpGet]
        [Route("admin/users/add")]
        public async Task<IActionResult> AddUser()
        {
            _logger.LogInformation("[+][GET] Admin add user page reached.");
            return View("User/AddUser");
        }


        [HttpPost]
        [Route("admin/users/add")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddUser([Bind][FromForm] AddUserRequest newUserAddRequest)
        {
            _logger.LogInformation("[+][POST] Admin add user page reached.");
            _logger.LogInformation("[+][POST] Admin add user received arguments: Email:{Email}, Role:{Role}, Password:[redacted].", newUserAddRequest?.Email, newUserAddRequest?.Role);
            try
            {
                if (!ModelState.IsValid)
                {
                    List<string> errorsList = ModelState.Values.SelectMany(value => value.Errors.Select(error => error.ErrorMessage)).ToList();
                    string errors = string.Join("\n", errorsList);
                    TempData["ErrorMessage"] = errors;
                    return RedirectToAction("AddUser", "Admin");
                }

                UserResponse newUserResponse = await _usersService.AddUser(newUserAddRequest);
                TempData["SuccessMessage"] = "User added with success !";
                return RedirectToAction("DisplayUsers", "Admin");
            }
            catch (DuplicateNameException dne)
            {
                _logger.LogError("[-] {Error}", dne.Message);
                TempData["DuplicateErrorMessage"] = dne.Message;
            }
            catch (Exception ex)
            {
                _logger.LogError("[-] {Error}", ex.Message);
                TempData["InvalidErrorMessage"] = ex.Message;
            }

            return RedirectToAction("AddUser", "Admin");
        }


        [HttpGet]
        [Route("admin/users/add/upload")]
        public async Task<IActionResult> UploadUsersFromExcel()
        {
            _logger.LogInformation("[+][GET] Admin upload users from excel page reached.");
            return View("User/UploadUsersFromExcel");
        }


        [HttpPost]
        [Route("admin/users/add/upload")]
        public async Task<IActionResult> UploadUsersFromExcel([FromForm] IFormFile excelFile)
        {
            _logger.LogInformation("[+][POST] Admin upload users from excel page reached.");
            _logger.LogInformation("[+][POST] Admin upload users from excel received arguments: FileName:{FileName}, FileLength:{FileLength}.", excelFile?.FileName, excelFile?.Length);

            if (excelFile == null || string.IsNullOrEmpty(excelFile.FileName))
            {
                TempData["ErrorMessage"] = "You have to upload an EXCEL file. Format extension is (.xlsx)";
                return View("User/UploadUsersFromExcel");
            }

            if(!Path.GetExtension(excelFile.FileName).Equals(".xlsx", StringComparison.OrdinalIgnoreCase))
            {
                TempData["ErrorMessage"] = "The only format extension accepted is of type (.xlsx)";
                return View("User/UploadUsersFromExcel");
            }
            try
            {
                int rowsInserted = await _usersService.UploadUsersFromExcel(excelFile);
                if(rowsInserted <= 0)
                {
                    TempData["ErrorMessage"] = "The upload has failed.";
                    return View("User/UploadUsersFromExcel");
                }

                TempData["SuccessMessage"] = $"{rowsInserted} users has been inserted.";
                return View("User/UploadUsersFromExcel");

            } catch(Exception ex)
            {
                _logger.LogError("[-] {Error}", ex.Message);
                TempData["ErrorMessage"] = ex.Message;
                return View("User/UploadUsersFromExcel");
            }
        }



        [HttpGet]
        [Route("admin/users/update/{UserId:guid}")]
        public async Task<IActionResult> UpdateSpecificUser([FromRoute] Guid UserId)
        {
            _logger.LogInformation("[+][GET] Admin update specific user page reached.");
            _logger.LogInformation($"[+][GET] Admin update specific user received queries : UserId:{UserId}");
            try
            {
                UserResponse? userResponse = await _usersService.GetUserById(UserId);
                if (userResponse is null)
                    return NotFound();
                UpdateUserRequest updateRequest = userResponse.ToUpdateUserRequest();
                return View("User/UpdateSpecificUser", updateRequest);
            }
            catch (Exception ex)
            {
                _logger.LogError("[-] {Error}", ex.Message);
                return LocalRedirect("/not-found");
            }
        }


        [HttpPost]
        [Route("admin/users/update/{UserId:guid}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateSpecificUser([Bind][FromForm] UpdateUserRequest updateUserRequest,[FromRoute] Guid UserId)
        {
            _logger.LogInformation("[+][POST] Admin update specific user page reached.");
            _logger.LogInformation("[+][POST] Admin update specific user received arguments: UserId:{UserId}, Password:[redacted].", UserId);
            try
            {
                if (!ModelState.IsValid)
                {
                    List<string> errorsList = ModelState.Values.SelectMany(value => value.Errors.Select(error => error.ErrorMessage)).ToList();
                    string errors = string.Join("\n", errorsList);
                    TempData["ErrorMessage"] = errors;
                    return RedirectToAction(nameof(UpdateSpecificUser), new { UserId });
                }

                updateUserRequest.UserId = UserId;
                UserResponse? updatedUser = await _usersService.UpdateUser(updateUserRequest);
                if (updatedUser is null)
                    return NotFound();
                TempData["SuccessMessage"] = "User updated with success !";
                return RedirectToAction("DisplayUsers");
            }
            catch (DuplicateNameException dne)
            {
                _logger.LogError("[-] {Error}", dne.Message);
                TempData["DuplicateErrorMessage"] = dne.Message;
            }
            catch (Exception ex)
            {
                _logger.LogError("[-] {Error}", ex.Message);
                TempData["InvalidErrorMessage"] = ex.Message;
            }
            return RedirectToAction(nameof(UpdateSpecificUser), new { UserId });
        }


        [HttpGet]
        [Route("admin/users/delete/{UserId:guid}")]
        public async Task<IActionResult> DeleteSpecificUser([FromRoute] Guid UserId)
        {
            _logger.LogInformation("[+][GET] Admin delete specific user page reached.");
            _logger.LogInformation($"[+][GET] Admin delete specific user page received queries: UserId:{UserId}.");
            try
            {
                UserResponse? userResponse = await _usersService.GetUserById(UserId);
                if (userResponse is null)
                    return NotFound();
                return View("User/DeleteSpecificUser", userResponse);
            }
            catch (Exception ex)
            {
                _logger.LogError("[-] {Error}", ex.Message);
                return LocalRedirect("/not-found");
            }
            
        }


        [HttpPost]
        [Route("admin/users/delete/{UserId:guid}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteSpecificUserConfirm([FromRoute] Guid UserId)
        {
            _logger.LogInformation("[+][POST] Admin delete specific user page reached.");
            _logger.LogInformation($"[+][POST] Admin delete specific user page received queries: UserId:{UserId}.");
            try
            {
                bool isDeleted = await _usersService.DeleteUser(UserId);
                if (isDeleted)
                {
                    TempData["SuccessMessage"] = "User deleted with success !";
                    return RedirectToAction("DisplayUsers", "Admin");
                }
                else
                {
                    TempData["InvalidErrorMessage"] = "User deletion failed !";
                    return RedirectToAction(nameof(DeleteSpecificUser), new { UserId });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError("[-] {Error}", ex.Message);
                TempData["InvalidErrorMessage"] = "User deletion failed !";
            }
            return RedirectToAction(nameof(DeleteSpecificUser), new { UserId });
        }

        #endregion

        #region CommunityActionsMethod
        [HttpGet]
        [Route("admin/comunities/view")]
        public async Task<IActionResult> DisplayComunities([FromQuery] string searchBy, [FromQuery] string searchString, [FromQuery] string sortBy = nameof(ComunityResponse.Name), [FromQuery] SortOption sortOption = SortOption.ASC)
        {
            _logger.LogInformation("[+][GET] Admin display communities page reached.");
            _logger.LogInformation($"[+][GET] Admin display communities received queries: SearchBy:{searchBy}, SearchString:{searchString}, SortBy:{sortBy}, SortOption:{sortOption}.");
            ViewBag.SearchFields = new Dictionary<string, string>()
            {
                {nameof(ComunityResponse.Name), "Comunity Name"},
                {nameof(ComunityResponse.Description), "Comunity Description"},
                {nameof(ComunityResponse.TeacherId), "Teacher Id"},
                {nameof(ComunityResponse.UsersCount), "User Counts"},
                {nameof(ComunityResponse.PostsCount), "Posts Counts"}
            };


            ViewBag.ExportingOptions = new List<string>()
            {
                    "ExportToPDF",
                    "ExportToCSV",
                    "ExportToEXCEL",
            };

            // Search and filter
            List<ComunityResponse> allFilteredResponses = await _comunitiesService.GetFilteredComunities(searchBy, searchString);
            ViewBag.CurrentSearchBy = searchBy;
            ViewBag.CurrentSearchString = searchString;


            // Sort
            List<ComunityResponse> sortedComunityResponses = await _comunitiesService.GetSortedComunities(allFilteredResponses, sortBy, sortOption);
            ViewBag.CurrentSortBy = sortBy;
            ViewBag.CurrentSortOrder = sortOption.ToString();

            return View("Comunity/DisplayComunities", sortedComunityResponses);
        }

        [HttpGet]
        [Route("admin/comunities/view/{ComId:guid}")]
        public async Task<IActionResult> DisplaySpecificComunity([FromRoute] Guid ComId, [FromQuery] int postsPage = 1, [FromQuery] int postsPageSize = 8, [FromQuery] int membersPage = 1, [FromQuery] int membersPageSize = 8)
        {
            _logger.LogInformation("[+][GET] Admin display specific community page reached.");
            _logger.LogInformation($"[+][GET] Admin display specific community received queries: ComId:{ComId}, PostsPage:{postsPage}, PostsPageSize:{postsPageSize}, MembersPage:{membersPage}, MembersPageSize:{membersPageSize}.");
            try
            {
                ComunityResponse? comResponse = await _comunitiesService.GetComunityByComId(ComId);
                if (comResponse is null)
                    return NotFound();

                // prepare paged posts
                var allPosts = await _postsService.GetAllFilteredPostsByComunitiy(ComId, string.Empty, string.Empty);
                int postsTotal = allPosts.Count;
                postsPage = Math.Max(1, postsPage);
                postsPageSize = Math.Clamp(postsPageSize, 1, 50);
                membersPage = Math.Max(1, membersPage);
                membersPageSize = Math.Clamp(membersPageSize, 1, 50);
                var pagedPosts = allPosts.Skip((postsPage - 1) * postsPageSize).Take(postsPageSize).ToList();

                // prepare paged members
                var allMembers = await _comunityMembersService.GetComunityMembers(ComId) ?? new List<ComunityMemberResponse>();
                int membersTotal = allMembers.Count;
                var pagedMembers = allMembers.Skip((membersPage - 1) * membersPageSize).Take(membersPageSize).ToList();

                var vm = new CRUDCoursesApp.ViewModels.ComunityDetailsViewModel()
                {
                    Comunity = comResponse,
                    PagedPosts = pagedPosts,
                    PostsPage = postsPage,
                    PostsPageSize = postsPageSize,
                    PostsTotal = postsTotal,
                    PagedMembers = pagedMembers,
                    MembersPage = membersPage,
                    MembersPageSize = membersPageSize,
                    MembersTotal = membersTotal
                };

                return View("Comunity/DisplaySpecificComunity", vm);
            }
            catch (Exception ex)
            {
                _logger.LogError("[-] {Error}", ex.Message);
                return LocalRedirect("/not-found");
            }
        }

        [HttpGet]
        [Route("admin/comunities/add")]
        public async Task<IActionResult> AddComunity()
        {
            _logger.LogInformation("[+][GET] Admin add community page reached.");
            _logger.LogInformation("[+][GET] Admin add community received queries: (aucun).");
            return View("Comunity/AddComunity");
        }

        [HttpPost]
        [Route("admin/comunities/add")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddComunity([Bind][FromForm] AddComunityRequest addComunityRequest)
        {
            _logger.LogInformation("[+][POST] Admin add community page reached.");
            _logger.LogInformation($"[+][POST] Admin add community received queries: AddComunityRequest:{addComunityRequest}.");
            try
            {
                if (!ModelState.IsValid)
                {
                    List<string> errorsList = ModelState.Values.SelectMany(value => value.Errors.Select(error => error.ErrorMessage)).ToList();
                    string errors = string.Join("\n", errorsList);
                    TempData["ErrorMessage"] = errors;
                    return RedirectToAction("AddComunity", "Admin");
                }

                ComunityResponse created = await _comunitiesService.AddComunity(addComunityRequest);
                TempData["SuccessMessage"] = "Community added successfully!";
                return RedirectToAction("DisplayComunities", "Admin");
            }
            catch (DuplicateNameException dne)
            {
                _logger.LogError("[-] {Error}", dne.Message);
                TempData["DuplicateErrorMessage"] = dne.Message;
            }
            catch (Exception ex)
            {
                _logger.LogError("[-] {Error}", ex.Message);
                TempData["InvalidErrorMessage"] = ex.Message;
            }

            return RedirectToAction("AddComunity", "Admin");
        }


        [HttpGet]
        [Route("admin/comunities/update/{ComId:guid}")]
        public async Task<IActionResult> UpdateComunity([FromRoute]Guid ComId)
        {
            _logger.LogInformation("[+][GET] Admin update community page reached.");
            _logger.LogInformation($"[+][GET] Admin update community received queries: ComId:{ComId}.");
            try
            {
                ComunityResponse? comResponse = await _comunitiesService.GetComunityByComId(ComId);
                if (comResponse is null)
                    return NotFound();
                return View("Comunity/UpdateComunity", comResponse);
            }
            catch (Exception ex)
            {
                _logger.LogError("[-] {Error}", ex.Message);
                return LocalRedirect("/not-found");
            }
        }


        [HttpPost]
        [Route("admin/comunities/update/{ComId:guid}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateSpecificComunity([Bind][FromForm] UpdateComunityRequest updateComunityRequest, [FromRoute] Guid ComId)
        {
            _logger.LogInformation("[+][POST] Admin update community page reached.");
            _logger.LogInformation($"[+][POST] Admin update community received queries: UpdateComunityRequest:{updateComunityRequest}, ComId:{ComId}.");
            try
            {
                if (!ModelState.IsValid)
                {
                    List<string>? errorsList = ModelState.Values.SelectMany(value => value.Errors.Select(error => error.ErrorMessage)).ToList();
                    SafeSetTempData("ErrorMessage", string.Join("\n", errorsList));
                    return RedirectToAction("UpdateComunity", new { ComId });
                }

                // ensure Id and TeacherId are set
                updateComunityRequest.Id = ComId;
                if (updateComunityRequest.TeacherId == Guid.Empty)
                {
                    ComunityResponse? existing = await _comunitiesService.GetComunityByComId(ComId);
                    if (existing is null)
                        return NotFound();
                    updateComunityRequest.TeacherId = existing.TeacherId;
                }

                ComunityResponse updated = await _comunitiesService.UpdateComunity(updateComunityRequest);
                SafeSetTempData("SuccessMessage", "Community updated successfully!");
                return RedirectToAction("DisplaySpecificComunity", new { ComId });
            }
            catch (DuplicateNameException dne)
            {
                _logger.LogError("[-] {Error}", dne.Message);
                SafeSetTempData("DuplicateErrorMessage", dne.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError("[-] {Error}", ex.Message);
                SafeSetTempData("InvalidErrorMessage", ex.Message);
            }

            return RedirectToAction("UpdateComunity", new { ComId });
        }

        [HttpGet]
        [Route("admin/comunities/delete/{ComId:guid}")]
        public async Task<IActionResult> DeleteSpecificComunity([FromRoute] Guid ComId)
        {
            _logger.LogInformation("[+][GET] Admin delete community page reached.");
            _logger.LogInformation($"[+][GET] Admin delete community received queries: ComId:{ComId}.");
            try
            {
                ComunityResponse? comResponse = await _comunitiesService.GetComunityByComId(ComId);
                if (comResponse is null)
                    return NotFound();
                return View("Comunity/DeleteSpecificComunity", comResponse);
            }
            catch (Exception ex)
            {
                _logger.LogError("[-] {Error}", ex.Message);
                return LocalRedirect("/not-found");
            }
        }


        [HttpPost]
        [Route("admin/comunities/delete/{ComId:guid}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteSpecificComunityConfirm([FromRoute] Guid ComId)
        {
            _logger.LogInformation("[+][POST] Admin delete community page reached.");
            _logger.LogInformation($"[+][POST] Admin delete community received queries: ComId:{ComId}.");
            try
            {
                bool deleted = await _comunitiesService.DeleteComunityByComId(ComId);
                if (deleted)
                {
                    SafeSetTempData("SuccessMessage", "Community deleted successfully.");
                    return RedirectToAction("DisplayComunities");
                }
                else
                {
                    SafeSetTempData("InvalidErrorMessage", "Community could not be deleted.");
                    return RedirectToAction("DisplaySpecificComunity", new { ComId });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError("[-] {Error}", ex.Message);
                SafeSetTempData("InvalidErrorMessage", ex.Message);
                return RedirectToAction("DisplaySpecificComunity", new { ComId });
            }
        }


        [HttpGet]
        [Route("admin/comunities/view/{ComId:guid}/users/view")]
        public async Task<IActionResult> DisplayUserByComunity([FromRoute] Guid ComId)
        {
            _logger.LogInformation("[+][GET] Admin display community members page reached.");
            _logger.LogInformation($"[+][GET] Admin display community members received queries: ComId:{ComId}.");
            try
            {
                ComunityResponse? comResponse = await _comunitiesService.GetComunityByComId(ComId);
                if (comResponse is null)
                    return NotFound();
                ViewBag.ComId = ComId;
                return View("Comunity/DisplayUserByComunity", comResponse.Users ?? new List<UserResponse>());
            }
            catch (ArgumentNullException ex) { 
                _logger.LogError("[-] {Error}", ex.Message);
                return NotFound();
            }
        }


        [HttpGet]
        [Route("admin/comunities/view/{ComId:guid}/users/add")] 
        public async Task<IActionResult> AddUserByComunity([FromRoute] Guid ComId)
        {
            _logger.LogInformation("[+][GET] Admin add community member page reached.");
            _logger.LogInformation($"[+][GET] Admin add community member received queries: ComId:{ComId}.");
            if (!(await _comunitiesService.GetAllComunities()).Any(c => c.Id == ComId))
                return NotFound();

            ViewBag.ComId = ComId;
            return View("Comunity/AddUserByComunity");
        }

        [HttpPost]
        [Route("admin/comunities/view/{ComId:guid}/users/add")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddUserByComunity([FromRoute] Guid ComId, [Bind][FromForm] AddUserRequest addUserRequest)
        {
            _logger.LogInformation("[+][POST] Admin add community member page reached.");
            _logger.LogInformation($"[+][POST] Admin add community member received queries: ComId:{ComId}, AddUserRequest:{addUserRequest}.");
            if (!ModelState.IsValid) 
            { 
                TempData["ErrorMessage"] = "Vérifie les renseignements du compte."; 
                return RedirectToAction(nameof(AddUserByComunity), new { ComId }); 
            }
            try
            {
                UserResponse user = await _usersService.AddUser(addUserRequest);
                await _comunityMembersService.AddComunityMember(new AddComunityMemberRequest { ComunityId = ComId, UserId = user.UserId, Role = ComunityRole.Member });
                TempData["SuccessMessage"] = "Le membre a été ajouté à la communauté.";
                return RedirectToAction(nameof(DisplayUserByComunity), new { ComId });
            }
            catch (Exception ex)
            { 
                _logger.LogError("[-] {Error}", ex.Message);
                TempData["ErrorMessage"] = ex.Message;
                return RedirectToAction(nameof(AddUserByComunity), new { ComId });
            }
        }


        [HttpGet]
        [Route("admin/comunities/view/{ComId:guid}/users/delete/{UserId:guid}")]
        public async Task<IActionResult> ConfirmDeleteUserByComunity([FromRoute] Guid ComId, [FromRoute] Guid UserId)
        {
            _logger.LogInformation("[+][GET] Admin confirm community member deletion page reached.");
            _logger.LogInformation($"[+][GET] Admin confirm community member deletion received queries: ComId:{ComId}, UserId:{UserId}.");
            try { 
                ViewBag.ComId = ComId;
                return View("Comunity/DeleteUserByComunity", await _usersService.GetUserById(UserId));
            }
            catch (ArgumentNullException ex) { 
                _logger.LogError("[-] {Error}", ex.Message);
                return NotFound();
            }
        }


        [HttpPost]
        [Route("admin/comunities/view/{ComId:guid}/users/delete/{UserId:guid}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteUserByComunity([FromRoute] Guid ComId, [FromRoute] Guid UserId)
        {
            _logger.LogInformation("[+][POST] Admin delete community member page reached.");
            _logger.LogInformation($"[+][POST] Admin delete community member received queries: ComId:{ComId}, UserId:{UserId}.");
            if (!await _comunityMembersService.RemoveComunityMember(ComId, UserId)) 
                TempData["ErrorMessage"] = "Ce membre n'a pas été trouvé dans cette communauté.";
            else 
                TempData["SuccessMessage"] = "Le membre a été retiré de la communauté.";

            return RedirectToAction(nameof(DisplayUserByComunity), new { ComId });
        }
        #endregion

        #region PostsActionMethods
        [HttpGet]
        [Route("admin/comunities/view/{ComId:guid}/posts/view")]
        public async Task<IActionResult> DisplayPostsByComunity([FromRoute] Guid ComId, [FromQuery] string searchBy, [FromQuery] string searchString, [FromQuery] string sortBy = nameof(PostResponse.Title), [FromQuery] SortOption sortOrder = SortOption.ASC)
        {
            _logger.LogInformation("[+][GET] Admin display community posts page reached.");
            _logger.LogInformation($"[+][GET] Admin display community posts received queries: ComId:{ComId}, SearchBy:{searchBy}, SearchString:{searchString}, SortBy:{sortBy}, SortOrder:{sortOrder}.");
            ViewBag.SearchFields = new Dictionary<string, string>()
            {
                {nameof(PostResponse.UserId), "Owner Id"},
                {nameof(PostResponse.Title), "Title"},
                {nameof(PostResponse.Body), "Body"},
                {nameof(PostResponse.CreatedAt), "Created At"}
            };

            ViewBag.ExportingOptions = new List<string>()
            {
                    "ExportToPDF",
                    "ExportToCSV",
                    "ExportToEXCEL",
            };
            try
            {
                ComunityResponse? comResponse = await _comunitiesService.GetComunityByComId(ComId);
                if (comResponse is null)
                    return NotFound();

                // Filter the posts
                List<PostResponse> comunityFilteredPosts = await _postsService.GetAllFilteredPostsByComunitiy(ComId, searchBy, searchString);
                ViewBag.CurrentSearchBy = searchBy;
                ViewBag.CurrentSearchString = searchString;

                // Sort the posts
                List<PostResponse> comunitySortedPosts = await _postsService.GetAllSortedPostsByComunity(ComId, comunityFilteredPosts, sortBy, sortOrder);
                ViewBag.CurrentSortBy = sortBy;
                ViewBag.CurrentSortOrder = sortOrder.ToString();
                ViewBag.ComId = ComId;
                ViewBag.PageTitle = $"Publications · {comResponse.Name}";

                return View("Post/DisplayPostsByComunity", comunitySortedPosts);
            }
            catch (ArgumentNullException ex)
            {
                _logger.LogError("[-] {Error}", ex.Message);
                return LocalRedirect("/not-found");
            }
        }


        [HttpGet]
        [Route("admin/comunities/view/{ComId:guid}/posts/add")]
        public async Task<IActionResult> AddPostByComunity([FromRoute] Guid ComId)
        {
            _logger.LogInformation("[+][GET] Admin add community post page reached.");
            _logger.LogInformation($"[+][GET] Admin add community post received queries: ComId:{ComId}.");
            ComunityResponse? community;
            try { community = await _comunitiesService.GetComunityByComId(ComId); }
            catch (ArgumentNullException ex) { _logger.LogError("[-] {Error}", ex.Message); return NotFound(); }
            if (community is null)
                return NotFound();
            ViewBag.ComId = ComId;
            ViewBag.Users = community.Users ?? new List<UserResponse>();
            return View("Post/AddPostByComunity");
        }

        [HttpPost]
        [Route("admin/comunities/view/{ComId:guid}/posts/add")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddPostByComunity([FromRoute] Guid ComId, [Bind][FromForm] AddPostRequest addPostRequest)
        {
            _logger.LogInformation("[+][POST] Admin add community post page reached.");
            _logger.LogInformation($"[+][POST] Admin add community post received queries: ComId:{ComId}, AddPostRequest:{addPostRequest}.");
            if (!ModelState.IsValid) 
            { 
                TempData["ErrorMessage"] = "Vérifie le titre, le message et l'auteur.";
                return RedirectToAction(nameof(AddPostByComunity), new { ComId });
            }
            try
            {
                addPostRequest.ComunityId = ComId;
                await _postsService.AddPost(addPostRequest);
                TempData["SuccessMessage"] = "La publication a été créée.";
                return RedirectToAction(nameof(DisplayPostsByComunity), new { ComId });
            }
            catch (Exception ex) { 
                _logger.LogError("[-] {Error}", ex.Message);
                TempData["ErrorMessage"] = ex.Message;
                return RedirectToAction(nameof(AddPostByComunity), new { ComId });
            }
        }


        [HttpPost]
        [Route("admin/comunities/view/{ComId:guid}/posts/delete/{UserId:guid}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeletePostsByComunity([FromRoute] Guid ComId, [FromRoute] Guid UserId)
        {
            _logger.LogInformation("[+][POST] Admin delete community post page reached.");
            _logger.LogInformation($"[+][POST] Admin delete community post received queries: ComId:{ComId}, UserId:{UserId}.");
            if (!await _postsService.DeletePostByPostId(UserId)) 
                TempData["ErrorMessage"] = "La publication est introuvable.";
            else 
                TempData["SuccessMessage"] = "La publication a été supprimée.";

            return RedirectToAction(nameof(DisplayPostsByComunity), new { ComId });
        }

        [HttpGet]
        [Route("admin/comunities/view/{ComId:guid}/posts/update/{UserId:guid}")]
        public async Task<IActionResult> UpdatePostByComunity([FromRoute]Guid ComId, [FromRoute]Guid UserId)
        {
            _logger.LogInformation("[+][GET] Admin update community post page reached.");
            _logger.LogInformation($"[+][GET] Admin update community post received queries: ComId:{ComId}, UserId:{UserId}.");
            try
            {
                PostResponse post = await _postsService.GetPostByPostId(UserId);
                ViewBag.ComId = ComId;
                return View("Post/UpdatePostByComunity", new UpdatePostRequest { Id = post.Id, ComunityId = ComId, UserId = post.UserId, Title = post.Title ?? "", Body = post.Body ?? "", ImagesPath = post.ImagesPath ?? new(), AdditionalsPath = post.AdditionalsPath ?? new() });
            }
            catch (KeyNotFoundException ex) { 
                _logger.LogError("[-] {Error}", ex.Message);
                return NotFound();
            }
        }

        [HttpPost]
        [Route("admin/comunities/view/{ComId:guid}/posts/update/{UserId:guid}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdatePostByComunity([FromRoute]Guid ComId, [FromRoute]Guid UserId, [Bind][FromForm] UpdatePostRequest request)
        {
            _logger.LogInformation("[+][POST] Admin update community post page reached.");
            _logger.LogInformation($"[+][POST] Admin update community post received queries: ComId:{ComId}, UserId:{UserId}, UpdatePostRequest:{request}.");
            if (!ModelState.IsValid) 
                return RedirectToAction(nameof(UpdatePostByComunity), new { ComId, UserId });
            try
            {
                request.UserId = UserId;
                request.ComunityId = ComId;
                PostResponse updatedPostResponse = await _postsService.UpdatePost(request);
                TempData["SuccessMessage"] = "La publication a été mise à jour.";
            }
            catch (Exception ex) { 
                _logger.LogError("[-] {Error}", ex.Message);
                TempData["ErrorMessage"] = ex.Message;
            }
            return RedirectToAction(nameof(DisplayPostsByComunity), new { ComId });
        }


        [HttpGet("/admin/posts")]
        public async Task<IActionResult> DisplayPosts()
        {
            _logger.LogInformation("[+][GET] Admin display all posts page reached.");
            _logger.LogInformation("[+][GET] Admin display all posts received queries: (aucun).");
            ViewBag.PageTitle = "Toutes les publications";
            ViewBag.ComId = Guid.Empty;

            ViewBag.ExportingOptions = new List<string>()
            {
                    "ExportToPDF",
                    "ExportToCSV",
                    "ExportToEXCEL",
            };

            return View("Post/DisplayPostsByComunity", await _postsService.GetAllPosts());
        }
        #endregion

        #region SignalActionsMethod
        [HttpGet("/admin/signals")]
        public async Task<IActionResult> DisplaySignals()
        {
            _logger.LogInformation("[+][GET] Admin display signals page reached.");
            _logger.LogInformation("[+][GET] Admin display signals received queries: (aucun).");
            ViewBag.ExportingOptions = new List<string>()
            {
                    "ExportToPDF",
                    "ExportToCSV",
                    "ExportToEXCEL",
            };

            List<SignalResponse> allSignals = await _signalsService.GetAllSignals();

            return View("Signal/DisplaySignals", allSignals);
        }

        [HttpGet("/admin/signals/add")]
        public async Task<IActionResult> AddSignal()
        {
            _logger.LogInformation("[+][GET] Admin add signal page reached.");
            _logger.LogInformation("[+][GET] Admin add signal received queries: (aucun).");
            return View("Signal/AddSignal", new AddSignalRequest());
        }

        [HttpPost("/admin/signals/add")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddSignal([Bind][FromForm]AddSignalRequest request)
        {
            _logger.LogInformation("[+][POST] Admin add signal page reached.");
            _logger.LogInformation($"[+][POST] Admin add signal received queries: AddSignalRequest:{request}.");
            if (!ModelState.IsValid) 
                return View("Signal/AddSignal", request);

            await _signalsService.AddSignal(request);
            TempData["SuccessMessage"] = "Le signalement technique a été créé.";

            return RedirectToAction(nameof(DisplaySignals));
        }

        [HttpGet("/admin/signals/update/{id:guid}")]
        public async Task<IActionResult> UpdateSignal([FromRoute]Guid id)
        {
            _logger.LogInformation("[+][GET] Admin update signal page reached.");
            _logger.LogInformation($"[+][GET] Admin update signal received queries: Id:{id}.");
            try
            {
                var signal = await _signalsService.GetSignalById(id);
                return View("Signal/UpdateSignal", new UpdateSignalRequest { Id = signal.Id, ProblemName = signal.ProblemName, ProblemDescription = signal.ProblemDescription, Level = signal.Level, Status = signal.Status, IsConfirmed = signal.IsConfirmed });
            }
            catch (KeyNotFoundException ex) { 
                _logger.LogError("[-] {Error}", ex.Message);
                return NotFound();
            }
        }

        [HttpPost("/admin/signals/update/{id:guid}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateSignal([FromRoute]Guid id, [Bind][FromForm] UpdateSignalRequest request)
        {
            _logger.LogInformation("[+][POST] Admin update signal page reached.");
            _logger.LogInformation($"[+][POST] Admin update signal received queries: Id:{id}, UpdateSignalRequest:{request}.");
            if (!ModelState.IsValid)
                return View("Signal/UpdateSignal", request);

            request.Id = id;
            SignalResponse updatedSignalResponse = await _signalsService.UpdateSignal(request);

            TempData["SuccessMessage"] = "Le signal technique a été mis à jour.";
            return RedirectToAction(nameof(DisplaySignals));
        }

        [HttpPost("/admin/signals/delete/{id:guid}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteSignal([FromRoute] Guid id)
        {
            _logger.LogInformation("[+][POST] Admin delete signal page reached.");
            _logger.LogInformation($"[+][POST] Admin delete signal received queries: Id:{id}.");
            bool deleted = await _signalsService.DeleteSignal(id);
            TempData[deleted ? "SuccessMessage" : "ErrorMessage"] = deleted ? "Le signal technique a été supprimé." : "Ce signal technique est introuvable.";
            return RedirectToAction(nameof(DisplaySignals));
        }

        [HttpGet("/admin/reports")]
        public async Task<IActionResult> DisplayReports([FromRoute] Guid? postId = null)
        {
            _logger.LogInformation("[+][GET] Admin display reports page reached.");
            _logger.LogInformation($"[+][GET] Admin display reports received queries: PostId:{postId}.");
            List<ReportResponse> reports = await _reportsService.GetAllReports();
            if (postId.HasValue) 
                reports = reports.Where(r => r.PostId == postId.Value).ToList();

            ViewBag.ExportingOptions = new List<string>()
            {
                    "ExportToPDF",
                    "ExportToCSV",
                    "ExportToEXCEL",
            };

            ViewBag.PostId = postId;
            ViewBag.PostTitles = (await _postsService.GetAllPosts()).ToDictionary(p => p.Id, p => p.Title ?? "Publication");
            return View("Report/DisplayReports", reports);
        }

        [HttpGet("/admin/reports/add")]
        public async Task<IActionResult> AddReport()
        {
            _logger.LogInformation("[+][GET] Admin add report page reached.");
            _logger.LogInformation("[+][GET] Admin add report received queries: (aucun).");
            ViewBag.Posts = await _postsService.GetAllPosts();
            return View("Report/AddReport", new AddReportRequest());
        }

        [HttpPost("/admin/reports/add")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddReport([Bind][FromForm] AddReportRequest request)
        {
            _logger.LogInformation("[+][POST] Admin add report page reached.");
            _logger.LogInformation($"[+][POST] Admin add report received queries: AddReportRequest:{request}.");
            if (!ModelState.IsValid) 
            { 
                ViewBag.Posts = await _postsService.GetAllPosts();
                return View("Report/AddReport", request);
            }
            try
            {
                request.StatusOfReport = ReportStatus.Received;
                await _reportsService.AddReport(request);
                TempData["SuccessMessage"] = "Le signalement de publication a été créé.";
                return RedirectToAction(nameof(DisplayReports));
            }
            catch (Exception ex) { 
                _logger.LogError("[-] {Error}", ex.Message);
                ModelState.AddModelError(string.Empty, ex.Message);
                ViewBag.Posts = await _postsService.GetAllPosts();
                return View("Report/AddReport", request);
            }
        }

        [HttpPost("/admin/reports/status/{id:guid}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateReportStatus([FromRoute]Guid id, [Bind][FromForm]ReportStatus status)
        {
            _logger.LogInformation("[+][POST] Admin update report status page reached.");
            _logger.LogInformation($"[+][POST] Admin update report status received queries: Id:{id}, Status:{status}.");
            try
            {
                ReportResponse report = await _reportsService.GetReportByReportId(id);
                await _reportsService.UpdateReport(new UpdateReportRequest { Id = report.Id, PostId = report.PostId, TypeOfReport = report.TypeOfReport, MessageOfReport = report.MessageOfReport, StatusOfReport = status });
                TempData["SuccessMessage"] = "Le statut du signalement a été mis à jour.";
            }
            catch (Exception ex) { 
                _logger.LogError("[-] {Error}", ex.Message);
                TempData["ErrorMessage"] = ex.Message;
            }
            return RedirectToAction(nameof(DisplayReports));
        }

        [HttpPost("/admin/reports/delete/{id:guid}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteReport([FromRoute]Guid id)
        {
            _logger.LogInformation("[+][POST] Admin delete report page reached.");
            _logger.LogInformation($"[+][POST] Admin delete report received queries: Id:{id}.");
            bool deleted = await _reportsService.DeleteReportByReportId(id);
            TempData[deleted ? "SuccessMessage" : "ErrorMessage"] = deleted ? "Le signalement a été supprimé." : "Ce signalement est introuvable.";
            return RedirectToAction(nameof(DisplayReports));
        }
        #endregion;

        #region ExportingData

        [HttpGet]
        [Route("admin/export/")]
        public async Task<IActionResult> HandleExports([FromQuery] string ModelToExport, [FromQuery] string TypeOfExport)
        {
            _logger.LogInformation("[+][GET] Admin handle exports page reached.");
            _logger.LogInformation($"[+][GET] Admin handle exports received queries: ModelToExport:{ModelToExport}, TypeOfExport:{TypeOfExport}.");
            if (string.IsNullOrEmpty(TypeOfExport))
                return BadRequest("TypeOfExport parameter is required.");

            Object RouteValues = new { ModelToExport = ModelToExport };

            switch (TypeOfExport)
            {
                case "ExportToPDF":
                    return RedirectToAction("ExportToPDF", RouteValues);

                case "ExportToCSV":
                    return RedirectToAction("ExportToCSV", RouteValues);

                case "ExportToEXCEL":
                    return RedirectToAction("ExportToEXCEL", RouteValues);

                default:
                    return BadRequest("TypeOfExports is unknown.");
 
            };

        }


        [HttpGet]
        [Route("admin/export/pdf")]
        public async Task<IActionResult> ExportToPDF([FromQuery] string ModelToExport)
        {
            _logger.LogInformation("[+][GET] Admin export to PDF page reached.");
            _logger.LogInformation($"[+][GET] Admin export to PDF received queries: ModelToExport:{ModelToExport}.");
            if(string.IsNullOrWhiteSpace(ModelToExport))
                return BadRequest("ModelToExport query parameter is required.");

            string? viewName = ModelToExport switch
            {
                "UserResponse" => "UsersPDF",
                "ComunityResponse" => "ComunitiesPDF",
                "PostResponse" => "PostsPDF",
                "ReportResponse" => "ReportsPDF",
                "SignalResponse" => "SignalsPDF",
                _ => null
            };

            if (viewName == null)
                return BadRequest($"Model unknown : {ModelToExport}");

            object? models = ModelToExport switch
            {
                "UserResponse" => await _usersService.GetAllUsers(),
                "ComunityResponse" => await _comunitiesService.GetAllComunities(),
                "PostResponse" => await _postsService.GetAllPosts(),
                "ReportResponse" => await _reportsService.GetAllReports(),
                "SignalResponse" => await _signalsService.GetAllSignals(),
                _ => null
            };

            return new ViewAsPdf($"PDF/{viewName}", models, ViewData)
            {
                PageMargins = new Rotativa.AspNetCore.Options.Margins() { Top = 20, Right = 20, Bottom = 20, Left = 20},
                PageSize = Rotativa.AspNetCore.Options.Size.A4,
                PageOrientation = Rotativa.AspNetCore.Options.Orientation.Landscape
            };
        }


        [HttpGet]
        [Route("admin/export/csv")]
        public async Task<IActionResult> ExportToCSV([FromQuery] string ModelToExport)
        {
            _logger.LogInformation("[+][GET] Admin export to CSV page reached.");
            _logger.LogInformation($"[+][GET] Admin export to CSV received queries: ModelToExport:{ModelToExport}.");

            if (string.IsNullOrWhiteSpace(ModelToExport))
                return BadRequest("ModelToExport query parameter is required.");

            string? fileName = ModelToExport switch
            {
                "UserResponse" => "Users.csv",
                "ComunityResponse" => "Communities.csv",
                "PostResponse" => "Posts.csv",
                "SignalResponse" => "Signals.csv",
                "ReportResponse" => "Reports.csv",
                _ => null
            };

            if (fileName == null)
                return BadRequest($"Model unknown : {ModelToExport}");

            MemoryStream? csvMemoryStream = ModelToExport switch
            {
                "UserResponse" => await _usersService.GetUsersCSV(),
                "ComunityResponse" => await _comunitiesService.GetComCSV(),
                "PostResponse" => await _postsService.GetPostsCSV(),
                "SignalResponse" => await _signalsService.GetSignalsCSV(),
                "ReportResponse" => await _reportsService.GetReportsCSV(),
                _ => null
            };

            if (csvMemoryStream == null)
                return BadRequest($"CSV File can't be null");

            return File(csvMemoryStream, "application/octet-stream", fileName);
        }


        [HttpGet]
        [Route("admin/export/excel")]
        public async Task<IActionResult> ExportToEXCEL([FromQuery] string ModelToExport)
        {
            _logger.LogInformation("[+][GET] Admin export to Excel page reached.");
            _logger.LogInformation($"[+][GET] Admin export to Excel received queries: ModelToExport:{ModelToExport}.");
            if (string.IsNullOrWhiteSpace(ModelToExport))
                return BadRequest("ModelToExport query parameter is required.");

            string? fileName = ModelToExport switch
            {
                "UserResponse" => "users.xlsx",
                "ComunityResponse" => "communities.xlsx",
                "PostResponse" => "posts.xlsx",
                "SignalResponse" => "signals.xlsx",
                "ReportResponse" => "reports.xlsx",
                _ => null
            };

            if (fileName == null)
                return BadRequest($"Model unknown : {ModelToExport}");

            MemoryStream? excelMemoryStream = ModelToExport switch
            {
                "UserResponse" => await _usersService.GetUsersEXCEL(),
                "ComunityResponse" => await _comunitiesService.GetComEXCEL(),
                "PostResponse" => await _postsService.GetPostsEXCEL(),
                "SignalResponse" => await _signalsService.GetSignalsEXCEL(),
                "ReportResponse" => await _reportsService.GetReportsEXCEL(),
                _ => null
            };

            if (excelMemoryStream == null)
                return BadRequest($"EXCEL File can't be null");

            return File(excelMemoryStream, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
        }

        #endregion

        

    }
}
