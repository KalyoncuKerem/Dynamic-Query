using System.Collections.Generic;
using System.Threading.Tasks;
using AutoMapper;
using MyProject.Core.DynamicQuery;
using MyProject.Domain.Entities;
using MyProject.Domain.Interfaces;
using MyProject.Dto.Image;

namespace MyProject.Business.Managers
{
    /// <summary>
    /// Manager katmanında yer alan ImageManager,
    /// Core katmanındaki PredicateBuilder yapısını kullanarak dinamik filtreleme yapar.
    /// </summary>
    public class ImageManager : IImageService
    {
        private readonly IImageDao _imageDao;
        private readonly IMapper _mapper;

        public ImageManager(IImageDao imageDao, IMapper mapper)
        {
            _imageDao = imageDao;
            _mapper = mapper;
        }

        /// <summary>
        /// ImageFilterRequestDto içindeki alanlara göre dinamik şekilde LINQ predicate'i kurar
        /// ve veritabanından filtrelenmiş listeyi döner.
        /// </summary>
        public async Task<List<ImageResponseDto>> GetTextAsync(ImageFilterRequestDto filter)
        {
            var predicate = PredicateBuilder.True<Image>();

            if (filter.Id is not null)
                predicate = predicate.And(x => x.Id == filter.Id.Value);

            if (!string.IsNullOrEmpty(filter.FileName))
                predicate = predicate.And(x => x.FileName.Contains(filter.FileName));

            if (!string.IsNullOrEmpty(filter.Url))
                predicate = predicate.And(x => x.Url.Contains(filter.Url));

            if (!string.IsNullOrEmpty(filter.CreatedBy))
                predicate = predicate.And(x => x.CreatedBy.Contains(filter.CreatedBy));

            var searchResult = await _imageDao.GetTextAsync(predicate);

            return _mapper.Map<List<ImageResponseDto>>(searchResult);
        }
    }
}
