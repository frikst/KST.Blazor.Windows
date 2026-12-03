using System;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using KST.Blazor.Windows.Abstractions;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace KST.Blazor.Windows.Internal.Interop
{
	/// <summary>
	/// Javascript interop service
	/// </summary>
	public class WindowHandlerInterop : IAsyncDisposable
	{
		private class WindowManagementCallbacks
		{
			public record ScreenInfo(int Left, int Top, int Width, int Height, bool IsPrimary);

			public record WindowPositionInfo(string WindowId, string Screen, int Left, int Top, int Width, int Height, int InnerWidth, int InnerHeight);

			private readonly WindowManagementImpl aWindowManagement;

			internal WindowManagementCallbacks(WindowManagementImpl windowManagement)
			{
				this.aWindowManagement = windowManagement;
			}

			[JSInvokable]
			public void OnWindowClosed(string[] ids)
			{
				this.aWindowManagement.OnWindowClosed(ids.Select(Guid.Parse).ToArray());
			}

			[JSInvokable]
			public void OnScreensChanged(ScreenInfo[] screens)
			{
				this.aWindowManagement.OnScreensChanged(screens.Select(x => new ScreenImpl(x.Left, x.Top, x.Width, x.Height, x.IsPrimary)));
			}

			[JSInvokable]
			public void OnWindowPositionsChanged(WindowPositionInfo[] windowPositions)
			{
				foreach (var windowPosition in windowPositions)
				{
					var screen = this.aWindowManagement.ScreenIndex[windowPosition.Screen];
					this.aWindowManagement.OnWindowPositionChanged(
						new Guid(windowPosition.WindowId),
						new WindowBoundaries(
							screen,
							windowPosition.Left - screen.Left,
							windowPosition.Top - screen.Top,
							windowPosition.Width,
							windowPosition.Height,
							windowPosition.InnerWidth,
							windowPosition.InnerHeight
						)
					);
				}
			}
		}

		private readonly IJSRuntime aJsRuntime;
		private IJSObjectReference? aModule;

		/// <summary>
		/// Initializes the javascript interop service
		/// </summary>
		/// <param name="jsRuntime">Javascript runtime used to communicate with javascript module</param>
		public WindowHandlerInterop(IJSRuntime jsRuntime)
		{
			this.aJsRuntime = jsRuntime;
		}

		/// <summary>
		/// Opens a new window using javascript
		/// </summary>
		/// <param name="id">Chosen window ID</param>
		/// <param name="bodyElementRef">Reference to the element that should be shown as a window content</param>
		/// <param name="windowPosition">Window features string</param>
		/// <param name="windowTitle">Initial window title</param>
		public async Task OpenWindowAsync(Guid id, ElementReference bodyElementRef, WindowPositionInterop windowPosition, string? windowTitle)
		{
			var module = await this.GetModule();
			await module.InvokeVoidAsync("OpenWindow", id.ToString(), bodyElementRef, windowPosition, windowTitle);
		}

		/// <summary>
		/// Assigns window management service with javascript module for it to be able to call callbacks.
		/// The method could be called only once.
		/// </summary>
		/// <param name="windowManagement"></param>
		public async Task AssignWindowManagementAsync(IWindowManagement windowManagement)
		{
			if (windowManagement is WindowManagementImpl impl)
			{
				var module = await this.GetModule();
				await module.InvokeVoidAsync("AssignWindowManagement", DotNetObjectReference.Create(new WindowManagementCallbacks(impl)));
			}
		}

		/// <summary>
		/// Changes the window title
		/// </summary>
		/// <param name="id">Window id</param>
		/// <param name="title">A new title</param>
		public async Task ChangeWindowTitleAsync(Guid id, string title)
		{
			var module = await this.GetModule();
			await module.InvokeVoidAsync("ChangeWindowTitle", id.ToString(), title);
		}

		/// <summary>
		/// Moves window to the given position
		/// </summary>
		/// <param name="id">Window id</param>
		/// <param name="newPosition"></param>
		/// <returns></returns>
		/// <exception cref="NotImplementedException"></exception>
		public async Task MoveWindowAsync(Guid id, WindowPositionInterop newPosition)
		{
			var module = await this.GetModule();
			await module.InvokeVoidAsync("MoveWindow", id.ToString(), newPosition);
		}

		/// <summary>
		/// Closes window
		/// </summary>
		/// <param name="id">Window id</param>
		/// <returns></returns>
		public async Task CloseWindowAsync(Guid id)
		{
			var module = await this.GetModule();
			await module.InvokeVoidAsync("CloseWindow", id.ToString());
		}

		/// <summary>
		/// Returns information about window management API availability
		/// </summary>
		/// <returns></returns>
		public async Task<FeatureStatus> GetWindowManagementAPIStatusAsync()
		{
			var module = await this.GetModule();
			return await module.InvokeAsync<FeatureStatus>("GetWindowManagementAPIStatus");
		}

		/// <summary>
		/// Initializes window management API if needed.
		/// </summary>
		/// <param name="enabled">True, if window management API should be enabled</param>
		public async Task SetWindowManagementAPIAsync(bool enabled)
		{
			var module = await this.GetModule();
			await module.InvokeVoidAsync("SetWindowManagementAPI", enabled);
		}

		/// <inheritdoc />
		public async ValueTask DisposeAsync()
		{
			if (this.aModule is not null)
			{
				try
				{
					await this.aModule.DisposeAsync();
				}
				catch (JSDisconnectedException)
				{
					// Ignore JSDisconnectedException, as it means the JS runtime is already disposed
				}
			}
		}

		private async Task<IJSObjectReference> GetModule()
		{
			if (this.aModule is not null)
				return this.aModule;

			var assemblyName = Assembly.GetExecutingAssembly().GetName();

			var jsPath = "/_content/";
			jsPath += $"{assemblyName.Name}/";
			jsPath += "WindowHandler.js";
			if (assemblyName.Version is not null)
				jsPath += $"?v={assemblyName.Version.ToString()}";

			this.aModule = await this.aJsRuntime.InvokeAsync<IJSObjectReference>("import", jsPath);

			await this.aModule.InvokeVoidAsync("Init");

			return this.aModule;
		}
	}
}
