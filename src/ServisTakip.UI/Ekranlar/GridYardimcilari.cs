using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;

namespace ServisTakip.UI.Ekranlar;

/// <summary>Sayfalarda tekrarlanan grid kurulumu.</summary>
internal static class GridYardimcilari
{
    /// <summary>Salt okunur, gruplamasız grid. Genişlikler oran olarak dağıtılır (<c>ColumnAutoWidth</c>).</summary>
    public static GridView Kur(GridControl grid, params (string Alan, string Baslik, int Genislik)[] kolonlar)
    {
        var gorunum = new GridView(grid);
        grid.MainView = gorunum;
        gorunum.OptionsBehavior.Editable = false;
        gorunum.OptionsView.ShowGroupPanel = false;
        gorunum.OptionsView.ShowIndicator = false;
        gorunum.OptionsView.ColumnAutoWidth = true;
        gorunum.OptionsSelection.EnableAppearanceFocusedCell = false;
        gorunum.OptionsCustomization.AllowGroup = false;
        TasarimSistemi.GridStilUygula(grid, gorunum);
        foreach (var (alan, baslik, genislik) in kolonlar)
        {
            gorunum.Columns.AddVisible(alan, baslik).Width = genislik;
        }

        return gorunum;
    }
}

/// <summary>
/// Gridde seçilen satırın kimliğini presenter'a bildirir. Grid, veri gelince ilk satırı kendiliğinden odaklar ama
/// presenter'a "seçim yok" denmiştir; o satıra tıklanınca <c>FocusedRowChanged</c> gelmez. Bu yüzden son bildirilen
/// kimlik tutulur, hem odak değişiminde hem <c>RowClick</c>'te karşılaştırılıp yalnızca değişince bildirilir.
/// </summary>
internal sealed class GridSecimi<T> where T : class
{
    private readonly GridControl _grid;
    private readonly GridView _gorunum;
    private readonly Func<T, int> _idAl;
    private readonly Action<int?> _secimDegisti;
    private bool _guncelleniyor;
    private int? _bildirilen;

    public GridSecimi(GridControl grid, GridView gorunum, Func<T, int> idAl, Action<int?> secimDegisti)
    {
        _grid = grid;
        _gorunum = gorunum;
        _idAl = idAl;
        _secimDegisti = secimDegisti;
        gorunum.FocusedRowChanged += (_, _) => Bildir();
        gorunum.RowClick += (_, _) => Bildir();
    }

    public void Goster(IReadOnlyList<T> satirlar, int? seciliId)
    {
        _guncelleniyor = true;
        try
        {
            _grid.DataSource = satirlar.ToList();
            var handle = GridControl.InvalidRowHandle;
            for (var i = 0; seciliId is not null && i < _gorunum.DataRowCount; i++)
            {
                if (_gorunum.GetRow(i) is T satir && _idAl(satir) == seciliId)
                {
                    handle = i;
                    break;
                }
            }

            _gorunum.FocusedRowHandle = handle;
            _bildirilen = seciliId;
            // Seçim yokken ilk satır odaklı görünmesin: yanıltıcı olur.
            _gorunum.OptionsSelection.EnableAppearanceFocusedRow = seciliId is not null;
        }
        finally
        {
            _guncelleniyor = false;
        }
    }

    private void Bildir()
    {
        if (_guncelleniyor)
        {
            return;
        }

        var id = _gorunum.GetFocusedRow() is T satir ? _idAl(satir) : (int?)null;
        if (id == _bildirilen)
        {
            return;
        }

        _bildirilen = id;
        _gorunum.OptionsSelection.EnableAppearanceFocusedRow = id is not null;
        _secimDegisti(id);
    }
}
