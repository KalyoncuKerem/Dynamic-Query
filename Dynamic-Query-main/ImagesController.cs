using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using MyProject.Business.Managers;
using MyProject.Dto.Common;
using MyProject.Dto.Image;

namespace MyProject.WebAPI.Controllers
{
    /// <summary>
    /// Controller katmanında yer alan ImagesController,
    /// manager katmanındaki ImageManager üzerinden dinamik filtreleme yapan endpoint'i sunar.
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    public class ImagesController : ControllerBase
    {
        private readonly IImageService _imageService;

        public ImagesController(IImageService imageService)
        {
            _imageService = imageService;
        }

        /// <summary>
        /// Gönderilen filtre kriterlerine göre dinamik olarak
        /// predicate oluşturan servis metodunu çağırır ve sonucu döner.
        /// </summary>
        [HttpPost("search")]
        public async Task<ActionResult<ApiResponseDto<List<ImageResponseDto>>>> GetText(
            [FromBody] ImageFilterRequestDto filter)
        {
            if (!ModelState.IsValid)
                return BadRequest(ApiResponseDto<object>.Fail("Invalid filter data"));

            try
            {
                var data = await _imageService.GetTextAsync(filter);

                if (filter.Id.HasValue && data.Count == 0)
                    return NotFound(ApiResponseDto<object>.Fail("Image not found"));

                if (!filter.Id.HasValue && data.Count == 0)
                    return NoContent();

                return Ok(ApiResponseDto<List<ImageResponseDto>>.Ok(data));
            }
            catch (Exception ex)
            {
                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    ApiResponseDto<object>.Fail($"Unexpected error: {ex.Message}")
                );
            }
        }
    }
}
